using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace StudentOffice {
 public class ApplicationField {
  public string Name,Label,Section,Kind;
  public int Max;
  public bool Required;
  public ApplicationField(string name,string label,string section,int max,bool required=true,string kind="text"){
   Name=name;Label=label;Section=section;Max=max;Required=required;Kind=kind;
  }
 }
 public class RecipientOffice {
  public string Id,School,Name,Position;
  public RecipientOffice(string id,string school,string name,string position){Id=id;School=school;Name=name;Position=position;}
  public override string ToString(){return School+" — "+Name;}
 }
 public partial class Office {
  // AIU's official structure, checked 2026-10-20. Saved requests keep their recipient snapshot.
  public static readonly Dictionary<string,string> ApplicationDefaults=new Dictionary<string,string>{
   {"University","Astana International University"},
   {"SourceUrl","https://aiu.kz/about/structure?lang=kk"}
  };
  public static readonly RecipientOffice[] RecipientOffices={
   new RecipientOffice("arts","Өнер және гуманитарлық ғылымдар жоғары мектебі","Ыбырай Саят Баймұратұлы","Өнер және гуманитарлық ғылымдар жоғары мектебінің деканы"),
   new RecipientOffice("it","Ақпараттық технологиялар және инженерия жоғары мектебі","Муканова Асель Сериковна","Ақпараттық технологиялар және инженерия жоғары мектебінің деканы"),
   new RecipientOffice("economics","Экономика жоғары мектебі","Смагулова Зубираш Калыбековна","Экономика жоғары мектебінің деканы"),
   new RecipientOffice("science","Жаратылыстану ғылымдары жоғары мектебі","Муратов Руслан Муратович","Жаратылыстану ғылымдары жоғары мектебінің деканы"),
   new RecipientOffice("law","Құқық жоғары мектебі","Исабай Нурбек","Құқық жоғары мектебінің деканы"),
   new RecipientOffice("pedagogy","Педагогикалық институт","Ахмадиева Жанна Қуанышқызы","Педагогикалық институт директоры")
  };
  public static readonly ApplicationField[] ApplicationFields={
   new ApplicationField("RecipientUniversity","Өтініш қабылдайтын университет","Өтініш кімге арналған",200,true,"university"),
   new ApplicationField("RecipientPosition","Басшының лауазымы","Өтініш кімге арналған",100),
   new ApplicationField("RecipientName","Басшының аты-жөні","Өтініш кімге арналған",100),
   new ApplicationField("StudentPhone","Байланыс телефоны","Байланыс деректері",20),
   new ApplicationField("StudentEmail","Email","Байланыс деректері",100,false,"email"),
   new ApplicationField("StudentAddress","Тұрғылықты мекенжайы","Байланыс деректері",250),
   new ApplicationField("SourceUniversity","Қазіргі / бұрынғы университет","Қазіргі / бұрынғы оқу орны",200,true,"university"),
   new ApplicationField("SourceFaculty","Факультеті","Қазіргі / бұрынғы оқу орны",150),
   new ApplicationField("SourceSpecialty","Білім беру бағдарламасы / мамандығы","Қазіргі / бұрынғы оқу орны",150),
   new ApplicationField("SourceCourse","Курсы","Қазіргі / бұрынғы оқу орны",1,true,"course"),
   new ApplicationField("SourceGroup","Тобы","Қазіргі / бұрынғы оқу орны",50),
   new ApplicationField("TargetUniversity","Қабылдайтын университет","Ауысатын / қайта қабылданатын оқу орны",200,true,"university"),
   new ApplicationField("TargetFaculty","Факультеті","Ауысатын / қайта қабылданатын оқу орны",150),
   new ApplicationField("TargetSpecialty","Білім беру бағдарламасы / мамандығы","Ауысатын / қайта қабылданатын оқу орны",150),
   new ApplicationField("TargetCourse","Қабылданатын курс","Ауысатын / қайта қабылданатын оқу орны",1,true,"course"),
   new ApplicationField("TargetGroup","Тобы (белгілі болса)","Ауысатын / қайта қабылданатын оқу орны",50,false),
   new ApplicationField("StudyLanguage","Оқу тілі","Ауысатын / қайта қабылданатын оқу орны",30,true,"language"),
   new ApplicationField("FundingType","Қаржыландыру түрі","Ауысатын / қайта қабылданатын оқу орны",30,true,"funding"),
   new ApplicationField("PreviousOrderNumber","Оқудан шығару бұйрығының нөмірі","Қайта қабылдау деректері",50,false),
   new ApplicationField("PreviousOrderDate","Оқудан шығару бұйрығының күні","Қайта қабылдау деректері",10,false,"date"),
   new ApplicationField("ExpulsionReason","Оқудан шығу себебі","Қайта қабылдау деректері",500,false,"textarea"),
   new ApplicationField("Attachments","Қоса берілетін құжаттар (әр жолға бір құжат)","Қосымшалар",1500,false,"textarea")
  };
  public static string ApplicationKind(string name){
   if(name.IndexOf("қалпына",StringComparison.OrdinalIgnoreCase)>=0)return "restoration";
   if(name.IndexOf("мамандық",StringComparison.OrdinalIgnoreCase)>=0)return "internal";
   if(name.IndexOf("университеттен",StringComparison.OrdinalIgnoreCase)>=0)return "incoming";
   return "outgoing";
  }
  static string Value(Dictionary<string,object>d,string key){object v;return d.TryGetValue(key,out v)?Convert.ToString(v):"";}
  static string Normal(string s){return Regex.Replace(s.Trim(),@"\s+"," ").ToUpperInvariant();}
  static Dictionary<string,object> ValidateApplicationDetails(Dictionary<string,object>d,string kind,DateTime applicationDate){
   string officeId=Text(d,"RecipientOfficeID",30,false);
   if(officeId!=""&&officeId!="manual"){
    var office=RecipientOffices.FirstOrDefault(o=>o.Id==officeId);
    if(office==null)throw new AppError("Жоғары мектепті немесе институтты тізімнен таңдаңыз.");
    if(Normal(Value(d,"RecipientUniversity"))!=Normal(ApplicationDefaults["University"]))throw new AppError("Бұл басшылар тізімі Astana International University үшін арналған.");
    d=new Dictionary<string,object>(d);
    d["RecipientName"]=office.Name;d["RecipientPosition"]=office.Position;
   }
   var result=new Dictionary<string,object>();
   foreach(var f in ApplicationFields){
    bool restoration=f.Section=="Қайта қабылдау деректері";
    string value=kind!="restoration"&&restoration?"":Text(d,f.Name,f.Max,false);
    if((f.Required||(restoration&&kind=="restoration"))&&value=="")throw new AppError("«"+f.Label+"» өрісін толтырыңыз.");
    if(Regex.IsMatch(value,@"[\x00-\x08\x0B\x0C\x0E-\x1F]")||(f.Kind!="textarea"&&(value.Contains("\n")||value.Contains("\r"))))throw new AppError("«"+f.Label+"» өрісінде жарамсыз таңба бар.");
    if(f.Kind=="course"&&(value.Length!=1||value[0]<'1'||value[0]>'6'))throw new AppError("Курс 1 мен 6 аралығында болуы керек.");
    if(f.Kind=="date"&&value!=""){
     DateTime parsed;if(!DateTime.TryParseExact(value,"yyyy-MM-dd",CultureInfo.InvariantCulture,DateTimeStyles.None,out parsed)||parsed.Year<1900||parsed>applicationDate)throw new AppError("Бұйрық күні өтініш күнінен кейін болмауы керек.");
    }
    result[f.Name]=value;
   }
   string phone=Value(result,"StudentPhone"),digits=Regex.Replace(phone,@"\D","");
   if(!Regex.IsMatch(phone,@"^\+?[0-9 ()-]+$")||digits.Length<10||digits.Length>15)throw new AppError("Байланыс телефоны 10–15 саннан тұруы керек.");
   string email=Value(result,"StudentEmail");
   if(email!=""&&!Regex.IsMatch(email,@"^[^\s@]+@[^\s@]+\.[^\s@]+$"))throw new AppError("Email мекенжайын дұрыс енгізіңіз.");
   if(!new[]{"Қазақша","Орысша","Ағылшынша"}.Contains(Value(result,"StudyLanguage")))throw new AppError("Оқу тілін тізімнен таңдаңыз.");
   if(!new[]{"Ақылы","Мемлекеттік грант","Басқа грант"}.Contains(Value(result,"FundingType")))throw new AppError("Қаржыландыру түрін тізімнен таңдаңыз.");
   bool same=Normal(Value(result,"SourceUniversity"))==Normal(Value(result,"TargetUniversity"));
   if(kind=="internal"&&!same)throw new AppError("Басқа мамандыққа ауысқанда екі университет атауы бірдей болуы керек.");
   if((kind=="incoming"||kind=="outgoing")&&same)throw new AppError("Университеттер арасында ауысқанда бастапқы және қабылдайтын университет әртүрлі болуы керек.");
   if(kind=="internal"&&Normal(Value(result,"SourceSpecialty"))==Normal(Value(result,"TargetSpecialty")))throw new AppError("Ауысатын мамандық қазіргі мамандықтан өзгеше болуы керек.");
   string recipient=Value(result,kind=="outgoing"?"SourceUniversity":"TargetUniversity");
   if(Normal(Value(result,"RecipientUniversity"))!=Normal(recipient))throw new AppError(kind=="outgoing"?"Басқа университетке ауысу өтініші қазіргі университет басшысына арналған.":"Өтініш қабылдайтын университет қабылданатын оқу орнымен сәйкес болуы керек.");
   return result;
  }
  static object SaveApplication(SqlConnection c,SqlTransaction t,Dictionary<string,object>d,Dictionary<string,object>user,bool update){
   int id=update?Number(d,"ApplicationID"):0,student=Number(d,"StudentID"),type=Number(d,"TypeID");
   string reason=Text(d,"Reason",500,true);DateTime date=Date(d,"ApplicationDate");
   if(reason.Length<5)throw new AppError("Өтініш себебін толық жазыңыз (кемінде 5 таңба).");
   if(update){
    var old=Rows(c,t,"SELECT StudentID,TypeID,Status FROM Application WITH(UPDLOCK,HOLDLOCK) WHERE ApplicationID=@p0",id);
    if(old.Count==0)throw new AppError("Өтініш табылмады.",404);
    if(Convert.ToInt32(old[0]["StudentID"])!=student||Convert.ToInt32(old[0]["TypeID"])!=type)throw new AppError("Тіркелген өтініштің студенті мен түрін өзгертуге болмайды.");
    if(new[]{"Мақұлданды","Қабылданбады"}.Contains(Value(old[0],"Status")))throw new AppError("Өңдеу үшін өтініш мәртебесін «Жаңа» етіп өзгертіңіз.",409);
   }
   var students=Rows(c,t,"SELECT LastName+N' '+FirstName AS StudentName,IIN AS StudentIIN,BirthDate AS StudentBirthDate FROM Student WHERE StudentID=@p0 AND IsDeleted=0",student);
   if(students.Count!=1)throw new AppError("Белсенді студентті таңдаңыз.");
   var s=students[0];
   if(!Regex.IsMatch(Value(s,"StudentIIN"),"^[0-9]{12}$")||Value(s,"StudentBirthDate")=="")throw new AppError("Алдымен студенттің ЖСН-ін және туған күнін «Студенттер» бөлімінде толтырыңыз.");
   if(String.CompareOrdinal(Value(s,"StudentBirthDate"),date.ToString("yyyy-MM-dd"))>=0)throw new AppError("Өтініш күні студенттің туған күнінен кейін болуы керек.");
   var types=Rows(c,t,"SELECT TypeName FROM ApplicationType WHERE TypeID=@p0",type);if(types.Count!=1)throw new AppError("Өтініш түрін таңдаңыз.");
   var details=ValidateApplicationDetails(d,ApplicationKind(Value(types[0],"TypeName")),date);
   // Preserve the applicant identity captured with the original signed request.
   var existing=update?Rows(c,t,"SELECT StudentName,StudentIIN,StudentBirthDate FROM ApplicationDetails WHERE ApplicationID=@p0",id):new List<Dictionary<string,object>>();
   foreach(var pair in existing.Count>0?existing[0]:s)details[pair.Key]=pair.Value;
   if(Convert.ToInt32(Scalar(c,t,"SELECT COUNT(*) FROM Application WITH(UPDLOCK,HOLDLOCK) WHERE StudentID=@p0 AND TypeID=@p1 AND ApplicationID<>@p2 AND Status IN(N'Жаңа',N'Қабылданды',N'Қаралуда',N'Қарастырылуда')",student,type,id))>0)throw new AppError("Бұл студенттің осы түрдегі ашық өтініші бар.",409);
   if(update)Changed(Execute(c,t,"UPDATE Application SET ApplicationDate=@p0,Reason=@p1,EmployeeID=@p2 WHERE ApplicationID=@p3 AND Version=@p4",date,reason,user["EmployeeID"],id,Version(d)));
   else id=Convert.ToInt32(Scalar(c,t,"INSERT Application(StudentID,TypeID,EmployeeID,ApplicationDate,Status,Reason) OUTPUT INSERTED.ApplicationID VALUES(@p0,@p1,@p2,@p3,@p4,@p5)",student,type,user["EmployeeID"],date,Statuses[0],reason));
   Execute(c,t,"DELETE FROM ApplicationDetails WHERE ApplicationID=@p0",id);
   var columns=new List<string>{"ApplicationID"};var parameters=new List<string>{"@p0"};var args=new List<object>{id};
   foreach(var pair in details){columns.Add("["+pair.Key+"]");parameters.Add("@p"+args.Count);args.Add(pair.Key=="PreviousOrderDate"&&Convert.ToString(pair.Value)==""?null:pair.Value);}
   Execute(c,t,"INSERT ApplicationDetails("+String.Join(",",columns)+") VALUES("+String.Join(",",parameters)+")",args.ToArray());
   return new{id=id};
  }
  static object ReadApplicationDocument(SqlConnection c,SqlTransaction t,int id){
   var apps=Rows(c,t,"SELECT a.*,ty.TypeName FROM Application a JOIN ApplicationType ty ON ty.TypeID=a.TypeID WHERE ApplicationID=@p0",id);
   if(apps.Count==0)throw new AppError("Өтініш табылмады.",404);
   var details=Rows(c,t,"SELECT * FROM ApplicationDetails WHERE ApplicationID=@p0",id);
   if(details.Count==0)throw new AppError("Өтініштің толық деректері жоқ. «Мәліметтерді толықтыру» арқылы сақтаңыз.");
   var a=apps[0];var d=details[0];
   ValidateApplicationDetails(d,ApplicationKind(Value(a,"TypeName")),DateTime.Parse(Value(a,"ApplicationDate"),CultureInfo.InvariantCulture));
   return new Dictionary<string,object>{{"application",a},{"details",d},{"text",ApplicationDocumentText(a,d)}};
  }
  public static string ApplicationDocumentText(Dictionary<string,object>a,Dictionary<string,object>d){
   Func<string,string> v=key=>Value(d,key);
   var text=new StringBuilder();
   text.AppendLine(v("RecipientUniversity"));
   text.AppendLine("Басшының лауазымы: "+v("RecipientPosition"));
   text.AppendLine("Кімге: "+v("RecipientName"));
   text.AppendLine("Кімнен: "+v("StudentName"));
   text.AppendLine("ЖСН: "+v("StudentIIN"));
   text.AppendLine("Туған күні: "+DateTime.Parse(v("StudentBirthDate")).ToString("dd.MM.yyyy"));
   text.AppendLine("Телефон: "+v("StudentPhone"));
   if(v("StudentEmail")!="")text.AppendLine("Email: "+v("StudentEmail"));
   text.AppendLine("Мекенжай: "+v("StudentAddress"));
   text.AppendLine();text.AppendLine("ӨТІНІШ № ӨТ-"+Convert.ToInt32(a["ApplicationID"]).ToString("D4"));text.AppendLine();
   bool restore=ApplicationKind(Value(a,"TypeName"))=="restoration";
   text.AppendLine("Өтініш түрі: "+Value(a,"TypeName")+".");
   text.AppendLine("Мен, "+v("StudentName")+", "+v("SourceUniversity")+" оқу орнының «"+v("SourceFaculty")+"» факультеті, «"+v("SourceSpecialty")+"» білім беру бағдарламасы бойынша "+v("SourceCourse")+"-курс, "+v("SourceGroup")+" тобының "+(restore?"бұрынғы студентімін.":"студентімін."));
   text.AppendLine("Мені "+v("TargetUniversity")+" оқу орнының «"+v("TargetFaculty")+"» факультетіне, «"+v("TargetSpecialty")+"» білім беру бағдарламасының "+v("TargetCourse")+"-курсына"+(v("TargetGroup")==""?"":", "+v("TargetGroup")+" тобына")+(restore?" оқуға қайта қабылдауыңызды сұраймын.":" ауыстыруыңызды сұраймын."));
   text.AppendLine("Оқу тілі: "+v("StudyLanguage")+". Қаржыландыру түрі: "+v("FundingType")+".");
   if(restore)text.AppendLine("Оқудан шығару бұйрығы: № "+v("PreviousOrderNumber")+", "+DateTime.Parse(v("PreviousOrderDate")).ToString("dd.MM.yyyy")+". Оқудан шығу себебі: "+v("ExpulsionReason")+".");
   text.AppendLine();text.AppendLine("Өтініш себебі: "+Value(a,"Reason"));text.AppendLine();
   text.AppendLine("Қоса берілетін құжаттар:");
   text.AppendLine(v("Attachments")==""?"Көрсетілмеген.":v("Attachments"));
   text.AppendLine();text.AppendLine("Өтініш күні: "+DateTime.Parse(Value(a,"ApplicationDate")).ToString("dd.MM.yyyy"));
   text.AppendLine("Студенттің қолы: ____________________     "+v("StudentName"));
   return text.ToString();
  }
 }
}
