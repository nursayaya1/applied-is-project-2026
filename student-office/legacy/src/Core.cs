using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;

namespace StudentOffice {
 public class AppError : Exception {
  public readonly int Status;
  public AppError(string text, int status=400) : base(text) { Status=status; }
 }
 public partial class Office {
  public static readonly JavaScriptSerializer Json=new JavaScriptSerializer{MaxJsonLength=8000000};
  public static readonly string[] Statuses={"Жаңа","Қарастырылуда","Мақұлданды","Қабылданбады"};
  public static readonly string[] StudyStatuses={"Оқиды","Академиялық демалыста","Оқудан шығарылған","Оқуды аяқтаған","Ауыстырылған","Қайта қабылданған"};
  const int Iterations=600000;
  public readonly string Database;
  public readonly bool Demo;
  readonly string connectionString;
  public static DateTime Today { get { return DateTime.UtcNow.AddHours(5).Date; } }
  public static string Root {
   get { var dir=new DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory); while(dir!=null){if(File.Exists(Path.Combine(dir.FullName,"config.json")))return dir.FullName;dir=dir.Parent;}throw new AppError("config.json табылмады."); }
  }
  public Office(){
   string file=Environment.GetEnvironmentVariable("STUDENT_OFFICE_CONFIG")??Path.Combine(Root,"config.json");
   var config=Json.Deserialize<Dictionary<string,object>>(File.ReadAllText(file));
   Database=Convert.ToString(config["database"]);Demo=config.ContainsKey("demo")&&Convert.ToBoolean(config["demo"]);
   connectionString=new SqlConnectionStringBuilder{DataSource=Convert.ToString(config["server"]),InitialCatalog=Database,IntegratedSecurity=true,Encrypt=false,ConnectTimeout=8,ApplicationName="StudentOffice"}.ConnectionString;
  }
  SqlConnection Connect(){var c=new SqlConnection(connectionString);c.Open();return c;}
  static SqlCommand Cmd(SqlConnection c,SqlTransaction t,string sql,params object[] args){
   var cmd=new SqlCommand(sql,c,t);cmd.CommandTimeout=20;
   for(int i=0;i<args.Length;i++)cmd.Parameters.AddWithValue("@p"+i,args[i]??DBNull.Value);
   return cmd;
  }
  static int Execute(SqlConnection c,SqlTransaction t,string sql,params object[] args){using(var q=Cmd(c,t,sql,args))return q.ExecuteNonQuery();}
  static object Scalar(SqlConnection c,SqlTransaction t,string sql,params object[] args){using(var q=Cmd(c,t,sql,args))return q.ExecuteScalar();}
  static List<Dictionary<string,object>> Rows(SqlConnection c,SqlTransaction t,string sql,params object[] args){
   var rows=new List<Dictionary<string,object>>();
   using(var q=Cmd(c,t,sql,args))using(var r=q.ExecuteReader())while(r.Read()){
    var row=new Dictionary<string,object>();
    for(int i=0;i<r.FieldCount;i++){
     object v=r.GetValue(i);
     if(v==DBNull.Value)v=null;
     else if(v is byte[])v=Convert.ToBase64String((byte[])v);
     else if(v is DateTime)v=((DateTime)v).ToString(r.GetDataTypeName(i)=="date"?"yyyy-MM-dd":"o");
     row[r.GetName(i)]=v;
    }
    rows.Add(row);
   }
   return rows;
  }
  public static string Text(Dictionary<string,object>d,string key,int max,bool required){
   object v;string s=d.TryGetValue(key,out v)?Convert.ToString(v).Trim():"";
   if(required&&s.Length==0)throw new AppError("Міндетті өрістерді толтырыңыз.");
   if(s.Length>max)throw new AppError("Мәтін тым ұзын: "+max+" таңбадан аспауы керек.");
   return s;
  }
  static string Password(Dictionary<string,object>d,string key){object v;string s=d.TryGetValue(key,out v)?Convert.ToString(v):"";if(s.Length>128)throw new AppError("Құпиясөз 128 таңбадан аспауы керек.");return s;}
  public static int Number(Dictionary<string,object>d,string key){object v;int n;if(!d.TryGetValue(key,out v)||!Int32.TryParse(Convert.ToString(v),out n)||n<1)throw new AppError("Тізімнен дұрыс мән таңдаңыз.");return n;}
  static byte[] Version(Dictionary<string,object>d){try{var bytes=Convert.FromBase64String(Text(d,"Version",50,true));if(bytes.Length!=8)throw new Exception();return bytes;}catch{throw new AppError("Жазбаны қайта ашып көріңіз.");}}
  static void Changed(int count){if(count!=1)throw new AppError("Жазба басқа терезеде өзгертілген. Тізімді жаңартып, қайта ашыңыз.",409);}
  static DateTime Date(Dictionary<string,object>d,string key){DateTime date;if(!DateTime.TryParseExact(Text(d,key,10,true),"yyyy-MM-dd",CultureInfo.InvariantCulture,DateTimeStyles.None,out date)||date>Today||date.Year<1900)throw new AppError("Күнді дұрыс енгізіңіз. Болашақ күнді таңдауға болмайды.");return date;}
  static void Exists(SqlConnection c,SqlTransaction t,string table,string field,int id){if(Convert.ToInt32(Scalar(c,t,"SELECT COUNT(*) FROM ["+table+"] WHERE ["+field+"]=@p0",id))==0)throw new AppError("Таңдалған жазба табылмады. Тізімді жаңартыңыз.");}
  static string Hex(byte[] bytes){return BitConverter.ToString(bytes).Replace("-","").ToLowerInvariant();}
  static byte[] Random(int length){var bytes=new byte[length];using(var rng=RandomNumberGenerator.Create())rng.GetBytes(bytes);return bytes;}
  static byte[] HashPassword(string password,byte[] salt,int iterations){using(var kdf=new Rfc2898DeriveBytes(password,salt,iterations,HashAlgorithmName.SHA256))return kdf.GetBytes(32);}
  static bool Equal(byte[] a,byte[] b){int diff=a.Length^b.Length;for(int i=0;i<Math.Min(a.Length,b.Length);i++)diff|=a[i]^b[i];return diff==0;}
  static string TokenHash(string token){using(var sha=SHA256.Create())return Hex(sha.ComputeHash(Encoding.UTF8.GetBytes(token??"")));}
  static Dictionary<string,object> RequireUser(SqlConnection c,SqlTransaction t,string token){
   if(token==null||!Regex.IsMatch(token,"^[a-f0-9]{64}$"))throw new AppError("Жүйеге кіріңіз.",401);
   var rows=Rows(c,t,"SELECT u.UserID,u.Username,u.EmployeeID,e.FullName FROM OfficeSession s JOIN OfficeUser u ON u.UserID=s.UserID JOIN Employee e ON e.EmployeeID=u.EmployeeID WHERE s.TokenHash=@p0 AND s.ExpiresAt>SYSUTCDATETIME()",TokenHash(token));
   if(rows.Count==0)throw new AppError("Кіру сеансы аяқталды. Қайта кіріңіз.",401);return rows[0];
  }
  static Dictionary<string,object> Session(SqlConnection c,SqlTransaction t,int userId){
   string token=Hex(Random(32));
   Execute(c,t,"DELETE OfficeSession WHERE UserID=@p0 AND ExpiresAt<=SYSUTCDATETIME()",userId);
   Execute(c,t,"INSERT OfficeSession(TokenHash,UserID,ExpiresAt) VALUES(@p0,@p1,DATEADD(hour,8,SYSUTCDATETIME()))",TokenHash(token),userId);
   return new Dictionary<string,object>{{"token",token},{"user",RequireUser(c,t,token)}};
  }
  static object Register(SqlConnection c,SqlTransaction t,Dictionary<string,object>d){
   string username=Text(d,"Username",40,true).ToLowerInvariant(),fullName=Text(d,"FullName",100,true),password=Password(d,"Password");
   if(!Regex.IsMatch(username,"^[a-z0-9_.-]{3,40}$"))throw new AppError("Логин: 3–40 латын әрпі, сан, нүкте, сызықша немесе астын сызу.");
   if(fullName.Length<3)throw new AppError("Аты-жөніңізді толық енгізіңіз.");
   if(password.Length<8)throw new AppError("Құпиясөз кемінде 8 таңбадан тұруы керек.");
   if(password!=Password(d,"ConfirmPassword"))throw new AppError("Құпиясөздер сәйкес келмейді.");
   if(Convert.ToInt32(Scalar(c,t,"SELECT COUNT(*) FROM OfficeUser WITH(UPDLOCK,HOLDLOCK) WHERE Username=@p0",username))>0)throw new AppError("Бұл логин тіркелген. Басқа логин таңдаңыз.",409);
   byte[] salt=Random(16),hash=HashPassword(password,salt,Iterations);
   int employee=Convert.ToInt32(Scalar(c,t,"INSERT Employee(FullName,Position) OUTPUT INSERTED.EmployeeID VALUES(@p0,N'Ауыстыру және қайта қалпына келтіру маманы')",fullName));
   int id=Convert.ToInt32(Scalar(c,t,"INSERT OfficeUser(Username,EmployeeID,PasswordHash,PasswordSalt,PasswordIterations) OUTPUT INSERTED.UserID VALUES(@p0,@p1,@p2,@p3,@p4)",username,employee,hash,salt,Iterations));
   return Session(c,t,id);
  }
  static object Login(SqlConnection c,SqlTransaction t,Dictionary<string,object>d){
   string username=Text(d,"Username",40,true).ToLowerInvariant(),password=Password(d,"Password");
   var users=Rows(c,t,"SELECT * FROM OfficeUser WITH(UPDLOCK,HOLDLOCK) WHERE Username=@p0",username);
   if(users.Count==0){HashPassword(password,new byte[16],Iterations);throw new AppError("Логин немесе құпиясөз қате.",401);}
   var u=users[0];DateTime locked;
   if(u["LockedUntil"]!=null&&DateTime.TryParse(Convert.ToString(u["LockedUntil"]),out locked)&&locked>DateTime.UtcNow)throw new AppError("Кіру әрекеті тым көп. Бір минуттан кейін қайталаңыз.",429);
   var actual=HashPassword(password,Convert.FromBase64String(Convert.ToString(u["PasswordSalt"])),Convert.ToInt32(u["PasswordIterations"]));
   if(!Equal(actual,Convert.FromBase64String(Convert.ToString(u["PasswordHash"])))){
    Execute(c,t,"UPDATE OfficeUser SET FailedLogins=CASE WHEN FailedLogins>=4 THEN 0 ELSE FailedLogins+1 END,LockedUntil=CASE WHEN FailedLogins>=4 THEN DATEADD(minute,1,SYSUTCDATETIME()) ELSE NULL END WHERE UserID=@p0",u["UserID"]);
    t.Commit();throw new AppError("Логин немесе құпиясөз қате.",401);
   }
   Execute(c,t,"UPDATE OfficeUser SET FailedLogins=0,LockedUntil=NULL WHERE UserID=@p0",u["UserID"]);
   return Session(c,t,Convert.ToInt32(u["UserID"]));
  }
  // Every data query requires a signed-in specialist, in both interfaces.
  static object Snapshot(SqlConnection c,SqlTransaction t,Dictionary<string,object>user,string database,bool demo){
   var result=new Dictionary<string,object>();
   result["user"]=user;result["meta"]=new{database=database,demo=demo,today=Today.ToString("yyyy-MM-dd"),version="0.8.0",statuses=Statuses,studyStatuses=StudyStatuses};
   result["students"]=Rows(c,t,"SELECT s.*,s.LastName+N' '+s.FirstName AS FullName,sp.SpecialtyName,sp.FacultyID,f.FacultyName,g.GroupName FROM Student s LEFT JOIN Specialty sp ON s.SpecialtyID=sp.SpecialtyID LEFT JOIN Faculty f ON sp.FacultyID=f.FacultyID LEFT JOIN StudentGroup g ON g.GroupID=s.GroupID ORDER BY s.StudentID DESC");
   result["applications"]=Rows(c,t,"SELECT a.ApplicationID,a.StudentID,a.TypeID,a.EmployeeID,a.ApplicationDate,a.Reason,a.Version,CASE a.Status WHEN N'Қабылданды' THEN N'Жаңа' WHEN N'Қаралуда' THEN N'Қарастырылуда' ELSE a.Status END AS Status,s.LastName+N' '+s.FirstName AS FullName,s.IsDeleted AS StudentDeleted,sp.SpecialtyName,sp.FacultyID,f.FacultyName,ty.TypeName,e.FullName AS EmployeeName FROM Application a JOIN Student s ON a.StudentID=s.StudentID JOIN ApplicationType ty ON ty.TypeID=a.TypeID LEFT JOIN Specialty sp ON sp.SpecialtyID=s.SpecialtyID LEFT JOIN Faculty f ON f.FacultyID=sp.FacultyID LEFT JOIN Employee e ON e.EmployeeID=a.EmployeeID ORDER BY a.ApplicationDate DESC,a.ApplicationID DESC");
   result["stats"]=Rows(c,t,"SELECT (SELECT COUNT(*) FROM Student WHERE IsDeleted=0) AS Students,(SELECT COUNT(*) FROM Application a JOIN ApplicationType ty ON ty.TypeID=a.TypeID WHERE ty.TypeName NOT LIKE N'%қалпына%') AS Transfers,(SELECT COUNT(*) FROM Application a JOIN ApplicationType ty ON ty.TypeID=a.TypeID WHERE ty.TypeName LIKE N'%қалпына%') AS Restorations,(SELECT COUNT(*) FROM Application WHERE Status IN(N'Қаралуда',N'Қарастырылуда')) AS Reviewing,(SELECT COUNT(*) FROM Application WHERE Status=N'Мақұлданды') AS Approved")[0];
   result["types"]=Rows(c,t,"SELECT * FROM ApplicationType ORDER BY TypeID");result["faculties"]=Rows(c,t,"SELECT * FROM Faculty ORDER BY FacultyID");result["specialties"]=Rows(c,t,"SELECT * FROM Specialty ORDER BY SpecialtyID");result["groups"]=Rows(c,t,"SELECT * FROM StudentGroup ORDER BY GroupName");
   result["decisions"]=Rows(c,t,"SELECT d.*,e.FullName AS EmployeeName FROM Decision d LEFT JOIN Employee e ON e.EmployeeID=d.EmployeeID ORDER BY DecisionID DESC");
   result["applicationDetails"]=Rows(c,t,"SELECT * FROM ApplicationDetails");
   result["universities"]=Rows(c,t,"SELECT UniversityID,UniversityName,City FROM University ORDER BY UniversityName");
   result["applicationFields"]=ApplicationFields;
   result["applicationDefaults"]=ApplicationDefaults;
   result["recipientOffices"]=RecipientOffices;
   return result;
  }
  static object SaveStudent(SqlConnection c,SqlTransaction t,Dictionary<string,object>d,bool update){
   string first=Text(d,"FirstName",50,true),last=Text(d,"LastName",50,true),iin=Text(d,"IIN",12,true),email=Text(d,"Email",100,false),phone=Text(d,"Phone",20,false),study=Text(d,"StudyStatus",50,true);
   if(!Regex.IsMatch(iin,"^[0-9]{12}$"))throw new AppError("Оқу жобасына арналған ЖСН дәл 12 саннан тұруы керек.");
   if(Array.IndexOf(StudyStatuses,study)<0)throw new AppError("Оқу мәртебесін тізімнен таңдаңыз.");
   if(email!=""&&!Regex.IsMatch(email,@"^[^\s@]+@[^\s@]+\.[^\s@]+$"))throw new AppError("Email мекенжайын дұрыс енгізіңіз.");
   if(phone!=""&&!Regex.IsMatch(phone,@"^\+?[0-9 ()-]{5,20}$"))throw new AppError("Телефон нөмірін дұрыс енгізіңіз.");
   int specialty=Number(d,"SpecialtyID"),group=Number(d,"GroupID"),course=Number(d,"Course"),id=update?Number(d,"StudentID"):0;
   if(course>6)throw new AppError("Курс 1 мен 6 аралығында болуы керек.");
   Exists(c,t,"Specialty","SpecialtyID",specialty);
   if(Convert.ToInt32(Scalar(c,t,"SELECT COUNT(*) FROM StudentGroup WHERE GroupID=@p0 AND SpecialtyID=@p1",group,specialty))!=1)throw new AppError("Топ таңдалған мамандыққа сәйкес келмейді.");
   if(Convert.ToInt32(Scalar(c,t,"SELECT COUNT(*) FROM Student WHERE IIN=@p0 AND StudentID<>@p1",iin,id))>0)throw new AppError("Бұл ЖСН бар. Белсенді немесе өшірілген студенттер тізімін тексеріңіз.",409);
   DateTime birth=Date(d,"BirthDate");
   if(update)Changed(Execute(c,t,"UPDATE Student SET FirstName=@p0,LastName=@p1,BirthDate=@p2,Phone=@p3,Email=@p4,SpecialtyID=@p5,IIN=@p6,Course=@p7,GroupID=@p8,StudyStatus=@p9 WHERE StudentID=@p10 AND Version=@p11 AND IsDeleted=0",first,last,birth,phone,email,specialty,iin,course,group,study,id,Version(d)));
   else id=Convert.ToInt32(Scalar(c,t,"INSERT Student(FirstName,LastName,BirthDate,Phone,Email,SpecialtyID,IIN,Course,GroupID,StudyStatus) OUTPUT INSERTED.StudentID VALUES(@p0,@p1,@p2,@p3,@p4,@p5,@p6,@p7,@p8,@p9)",first,last,birth,phone,email,specialty,iin,course,group,study));
   return new{id=id};
  }
  public object Run(string action,Dictionary<string,object>d,string token=null){
   using(var c=Connect())using(var t=c.BeginTransaction(IsolationLevel.Serializable)){
    object result;
    if(action=="auth.register")result=Register(c,t,d);
    else if(action=="auth.login")result=Login(c,t,d);
    else if(action=="auth.logout"){Execute(c,t,"DELETE OfficeSession WHERE TokenHash=@p0",TokenHash(token));result=new{signedOut=true};}
    else {
     var user=RequireUser(c,t,token);
     if(action=="snapshot")result=Snapshot(c,t,user,Database,Demo);
     else if(action=="student.create"||action=="student.update")result=SaveStudent(c,t,d,action=="student.update");
     else if(action=="student.delete"||action=="student.restore"){
      int id=Number(d,"StudentID");bool deleting=action=="student.delete";
      Changed(Execute(c,t,"UPDATE Student SET IsDeleted=@p0 WHERE StudentID=@p1 AND Version=@p2 AND IsDeleted=@p3",deleting,id,Version(d),!deleting));result=new{id=id};
     }else if(action=="application.create"||action=="application.update"){
      result=SaveApplication(c,t,d,user,action=="application.update");
     }else if(action=="application.document"){
      result=ReadApplicationDocument(c,t,Number(d,"ApplicationID"));
     }else if(action=="application.status"){
      int id=Number(d,"ApplicationID");string status=Text(d,"Status",50,true),comment=Text(d,"Comment",255,false);
      if(Array.IndexOf(Statuses,status)<0)throw new AppError("Мәртебені тізімнен таңдаңыз.");
      if(status=="Қабылданбады"&&comment.Length<5)throw new AppError("Қабылдамау себебін жазыңыз (кемінде 5 таңба).");
      if(Convert.ToInt32(Scalar(c,t,"SELECT COUNT(*) FROM Application a JOIN Student s ON a.StudentID=s.StudentID WHERE a.ApplicationID=@p0 AND s.IsDeleted=0",id))!=1)throw new AppError("Өтініш табылмады немесе студент өшірілген. Алдымен студентті қалпына келтіріңіз.");
      if(status=="Мақұлданды")ReadApplicationDocument(c,t,id);
      Changed(Execute(c,t,"UPDATE Application SET Status=@p0,EmployeeID=@p1 WHERE ApplicationID=@p2 AND Version=@p3",status,user["EmployeeID"],id,Version(d)));
      Execute(c,t,"INSERT Decision(ApplicationID,EmployeeID,DecisionDate,DecisionStatus,Comment) VALUES(@p0,@p1,@p2,@p3,@p4)",id,user["EmployeeID"],Today,status,comment);result=new{id=id,status=status};
     }else throw new AppError("Белгісіз әрекет.");
    }
    t.Commit();return result;
   }
  }
 }
}
