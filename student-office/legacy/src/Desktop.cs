using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using StudentOffice;

static class Program {
 [STAThread] static void Main(){
  Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
  try {
   while(true){
    string token;Dictionary<string,object> user;
    using(var login=new LoginForm()){if(login.ShowDialog()!=DialogResult.OK)return;token=login.Token;user=login.User;}
    using(var main=new MainForm(token,user)){Application.Run(main);if(!main.SignedOut)return;}
   }
  }catch(Exception e){MessageBox.Show(e.Message,"Студенттер АЖО",MessageBoxButtons.OK,MessageBoxIcon.Error);}
 }
}
public class Choice {public int Id;public string Text;public Choice(int id,string text){Id=id;Text=text;}public override string ToString(){return Text;}}
public static class UI {
 public static readonly Color Blue=Color.FromArgb(49,94,231),Ink=Color.FromArgb(35,51,77),Muted=Color.FromArgb(129,144,164),Bg=Color.FromArgb(246,248,252),Line=Color.FromArgb(230,235,243);
 public static Font Font(float size=10,FontStyle style=FontStyle.Regular){return new Font("Segoe UI",size,style);}
 public static Label Label(string text,int size=10,Color? color=null,bool bold=false){return new Label{Text=text,Font=Font(size,bold?FontStyle.Bold:FontStyle.Regular),ForeColor=color??Ink,AutoSize=false,TextAlign=ContentAlignment.MiddleLeft};}
 public static Button Button(string text,EventHandler click,bool primary=false){var b=new Button{Text=text,Font=Font(10),FlatStyle=FlatStyle.Flat,BackColor=primary?Blue:Color.White,ForeColor=primary?Color.White:Ink,Height=37,AutoSize=true,MinimumSize=new Size(98,37),Padding=new Padding(9,0,9,0),Cursor=Cursors.Hand,Margin=new Padding(6,0,0,0)};b.FlatAppearance.BorderColor=primary?Blue:Line;b.Click+=click;return b;}
 public static string S(Dictionary<string,object>d,string key){object v;return d.TryGetValue(key,out v)?Convert.ToString(v):"";}
 public static int I(Dictionary<string,object>d,string key){int v;return Int32.TryParse(S(d,key),out v)?v:0;}
 public static bool Deleted(Dictionary<string,object>d){return d.ContainsKey("IsDeleted")&&Convert.ToBoolean(d["IsDeleted"]);}
 public static string Date(string value){DateTime d;return DateTime.TryParse(value,out d)?d.ToString("dd.MM.yyyy"):"—";}
 public static void Error(Exception e){MessageBox.Show(e is AppError?e.Message:"Әрекет орындалмады. SQL Server қосылымын тексеріңіз.","Студенттер АЖО",MessageBoxButtons.OK,MessageBoxIcon.Warning);}
 public static ComboBox Combo(IEnumerable<Dictionary<string,object>>rows,string key,string label,int selected=0){var c=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,Font=Font()};Fill(c,rows,key,label,selected);return c;}
 public static void Fill(ComboBox c,IEnumerable<Dictionary<string,object>>rows,string key,string label,int selected=0){c.Items.Clear();c.Items.Add(new Choice(0,"Таңдаңыз"));foreach(var r in rows)c.Items.Add(new Choice(I(r,key),S(r,label)));c.SelectedIndex=0;for(int i=1;i<c.Items.Count;i++)if(((Choice)c.Items[i]).Id==selected)c.SelectedIndex=i;}
 public static int Selected(ComboBox c){return c.SelectedItem is Choice?((Choice)c.SelectedItem).Id:0;}
 public static TableLayoutPanel FormLayout(Form form,string title,string note,int width=640,int height=740){
  form.Text="Студенттер АЖО — "+title;form.Size=new Size(width,height);form.MinimumSize=new Size(500,450);form.StartPosition=FormStartPosition.CenterParent;form.Font=Font();form.BackColor=Bg;form.MaximizeBox=false;form.MinimizeBox=false;
  var root=new Panel{Dock=DockStyle.Fill,Padding=new Padding(25),AutoScroll=true};form.Controls.Add(root);
  var p=new TableLayoutPanel{Dock=DockStyle.Top,AutoSize=true,ColumnCount=1,RowCount=0};p.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));root.Controls.Add(p);
  Add(p,Label(title,21,Ink,true),48);if(note!="")Add(p,Label(note,9,Muted),45);return p;
 }
 public static void Add(TableLayoutPanel p,Control control,int height){int row=p.RowCount++;p.RowStyles.Add(new RowStyle(SizeType.Absolute,height));control.Dock=DockStyle.Fill;p.Controls.Add(control,0,row);}
 public static void Field(TableLayoutPanel p,string name,Control c,int height=42){Add(p,Label(name,9,Muted),23);c.Margin=new Padding(0,2,0,10);Add(p,c,height);}
 public static void FieldGrid(TableLayoutPanel p,params object[] fields){
  int n=fields.Length/2,rows=(n+1)/2;var grid=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=2,RowCount=rows};grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50));grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50));
  for(int row=0;row<rows;row++)grid.RowStyles.Add(new RowStyle(SizeType.Absolute,79));
  for(int i=0;i<n;i++){var panel=new Panel{Dock=DockStyle.Fill,Margin=new Padding(i%2==0?0:9,0,i%2==0?9:0,0)};var label=Label(Convert.ToString(fields[i*2]),9,Muted);label.Dock=DockStyle.Top;label.Height=25;var c=(Control)fields[i*2+1];c.Dock=DockStyle.Top;c.Height=31;var pad=new Panel{Dock=DockStyle.Fill,Padding=new Padding(0,3,0,0)};pad.Controls.Add(c);panel.Controls.Add(pad);panel.Controls.Add(label);grid.Controls.Add(panel,i%2,i/2);}Add(p,grid,rows*79);
 }
 public static void Buttons(TableLayoutPanel p,params Button[] buttons){var flow=new FlowLayoutPanel{FlowDirection=FlowDirection.RightToLeft,Padding=new Padding(0,12,0,0)};foreach(var b in buttons)flow.Controls.Add(b);Add(p,flow,65);}
}
public class LoginForm:Form {
 public string Token;public Dictionary<string,object>User;bool registering,busy;
 readonly Office office=new Office();
 public LoginForm(){Render();FormClosing+=(s,e)=>{if(busy)e.Cancel=true;};}
 void Render(){
  Controls.Clear();var p=UI.FormLayout(this,registering?"Маман ретінде тіркелу":"Жүйеге кіру","Студенттерді ауыстыру және қайта қалпына келтіру АЖО",520,registering?660:540);
  TextBox name=new TextBox{MaxLength=100},username=new TextBox{MaxLength=40},password=new TextBox{UseSystemPasswordChar=true,MaxLength=128},confirm=new TextBox{UseSystemPasswordChar=true,MaxLength=128};
  if(registering)UI.Field(p,"Аты-жөніңіз",name);UI.Field(p,"Логин (латын әріптері, сандар)",username);UI.Field(p,"Құпиясөз"+(registering?" (кемінде 8 таңба)":""),password);if(registering)UI.Field(p,"Құпиясөзді қайталау",confirm);
  var error=UI.Label("",9,Color.FromArgb(184,80,91));UI.Add(p,error,53);
  var submit=UI.Button(registering?"Тіркелу":"Кіру",null,true);var toggle=UI.Button(registering?"Кіруге оралу":"Аккаунт ашу",(s,e)=>{registering=!registering;Render();});UI.Buttons(p,submit,toggle);AcceptButton=submit;
  submit.Click+=async(s,e)=>{
   var values=new Dictionary<string,object>{{"Username",username.Text},{"Password",password.Text},{"FullName",name.Text},{"ConfirmPassword",confirm.Text}};
   busy=true;submit.Enabled=false;toggle.Enabled=false;error.Text="Күте тұрыңыз…";
   try{var result=(Dictionary<string,object>)await Task.Run(()=>office.Run(registering?"auth.register":"auth.login",values));Token=Convert.ToString(result["token"]);User=(Dictionary<string,object>)result["user"];busy=false;DialogResult=DialogResult.OK;Close();}
   catch(Exception ex){error.Text=ex is AppError?ex.Message:"SQL Server қосылымын тексеріңіз.";}
   finally{busy=false;submit.Enabled=true;toggle.Enabled=true;}
  };
 }
}
public class MainForm:Form {
 public readonly Office Office=new Office();public Dictionary<string,object>Data;public readonly string Token;public readonly Dictionary<string,object>User;public bool SignedOut;
 Panel content;DataGridView grid;TextBox search;ComboBox filter;string section="overview";bool archived;string appStatus="";readonly Dictionary<string,Button>nav=new Dictionary<string,Button>();
 public MainForm(string token,Dictionary<string,object>user){
  Token=token;User=user;Text="Студенттер АЖО";Size=new Size(1380,820);MinimumSize=new Size(1080,700);StartPosition=FormStartPosition.CenterScreen;BackColor=UI.Bg;Font=UI.Font();
  var side=new Panel{Dock=DockStyle.Left,Width=215,BackColor=Color.White};var logo=UI.Label("Студент АЖО",22,UI.Blue,true);logo.SetBounds(22,30,190,55);side.Controls.Add(logo);var note=UI.Label("Ауыстыру және қайта\nқалпына келтіру",10,UI.Muted);note.SetBounds(25,112,175,58);side.Controls.Add(note);
  string[] keys={"overview","students","applications"},names={"Басты бет","Студенттер","Өтініштер"};for(int i=0;i<keys.Length;i++){string key=keys[i];var b=UI.Button(names[i],(s,e)=>{section=key;archived=false;appStatus="";Render();});b.AutoSize=false;b.TextAlign=ContentAlignment.MiddleLeft;b.SetBounds(15,222+i*51,185,43);b.FlatAppearance.BorderSize=0;nav[key]=b;side.Controls.Add(b);}
  var logout=UI.Button("Аккаунттан шығу",(s,e)=>{try{Office.Run("auth.logout",new Dictionary<string,object>(),Token);SignedOut=true;Close();}catch(Exception ex){UI.Error(ex);}});logout.Dock=DockStyle.Bottom;side.Controls.Add(logout);
  var shell=new Panel{Dock=DockStyle.Fill};Controls.Add(shell);Controls.Add(side);var top=new Panel{Dock=DockStyle.Top,Height=68,BackColor=Color.White,Padding=new Padding(26,0,20,0)};var title=UI.Label("Академиялық кеңсе",10,UI.Muted);title.Dock=DockStyle.Left;title.Width=300;top.Controls.Add(title);var profile=UI.Label(UI.S(user,"FullName")+"  ·  "+UI.S(user,"Username"),10,UI.Ink);profile.Dock=DockStyle.Right;profile.Width=410;top.Controls.Add(profile);shell.Controls.Add(top);
  var footer=UI.Label("   SQL Server  ·  "+Office.Database+"   |   "+Office.Today.ToString("dd.MM.yyyy"),8,UI.Muted);footer.Height=32;footer.Dock=DockStyle.Bottom;shell.Controls.Add(footer);content=new Panel{Dock=DockStyle.Fill,Padding=new Padding(25,20,25,12)};shell.Controls.Add(content);content.BringToFront();Shown+=(s,e)=>Reload();
 }
 public List<Dictionary<string,object>>Rows(string key){return (List<Dictionary<string,object>>)Data[key];}
 public object Call(string action,Dictionary<string,object>d){return Office.Run(action,d,Token);}
 public void Reload(){try{Data=(Dictionary<string,object>)Call("snapshot",new Dictionary<string,object>());Render();}catch(AppError e){UI.Error(e);if(e.Status==401){SignedOut=true;Close();}}catch(Exception e){UI.Error(e);}}
 void Render(){
  if(Data==null)return;content.Controls.Clear();foreach(var item in nav){item.Value.BackColor=item.Key==section?Color.FromArgb(237,242,255):Color.White;item.Value.ForeColor=item.Key==section?UI.Blue:UI.Muted;}
  var layout=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=4};layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));layout.RowStyles.Add(new RowStyle(SizeType.Absolute,85));layout.RowStyles.Add(new RowStyle(SizeType.Absolute,section=="overview"?120:0));layout.RowStyles.Add(new RowStyle(SizeType.Absolute,76));layout.RowStyles.Add(new RowStyle(SizeType.Percent,100));content.Controls.Add(layout);
  var head=new Panel{Dock=DockStyle.Fill};layout.Controls.Add(head,0,0);var title=UI.Label(section=="overview"?"Басты бет":section=="students"?"Студенттер":"Өтініштер",24,UI.Ink,true);title.SetBounds(0,0,350,42);head.Controls.Add(title);var note=UI.Label(section=="overview"?"SQL деректерінен есептелетін ағымдағы көрсеткіштер.":section=="students"?"Жеке мәліметтер, мамандық, топ және оқу мәртебесі.":"Ауыстыру және қайта қабылдау өтініштерін басқару.",9,UI.Muted);note.SetBounds(0,44,710,25);head.Controls.Add(note);
  var actions=new FlowLayoutPanel{Dock=DockStyle.Right,Width=350,FlowDirection=FlowDirection.RightToLeft,Padding=new Padding(0,3,0,0)};head.Controls.Add(actions);actions.BringToFront();actions.Controls.Add(UI.Button(section=="students"?"+ Студент қосу":"+ Жаңа өтініш",(s,e)=>{if(section=="students"){using(var f=new StudentDialog(this,null))if(f.ShowDialog(this)==DialogResult.OK)Reload();}else{using(var f=new FullApplicationDialog(this))if(f.ShowDialog(this)==DialogResult.OK)Reload();}},true));actions.Controls.Add(UI.Button("Жаңарту",(s,e)=>Reload()));if(section=="overview")layout.Controls.Add(Metrics(),0,1);
  var tools=new Panel{Dock=DockStyle.Fill};layout.Controls.Add(tools,0,2);var hint=UI.Label("Іздеу: аты-жөні, ЖСН, тобы немесе өтініш",8,UI.Muted);hint.SetBounds(0,3,390,20);tools.Controls.Add(hint);search=new TextBox{Font=UI.Font(11)};search.SetBounds(0,28,310,31);tools.Controls.Add(search);filter=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,Location=new Point(325,28),Width=180};
  if(section=="students"){filter.Items.AddRange(new string[]{"Белсенді жазбалар","Өшірілгендер"});filter.SelectedIndex=archived?1:0;filter.SelectedIndexChanged+=(s,e)=>{archived=filter.SelectedIndex==1;FillGrid();};}else{filter.Items.Add("Барлық мәртебе");filter.Items.AddRange(Office.Statuses);filter.SelectedIndex=appStatus==""?0:Array.IndexOf(Office.Statuses,appStatus)+1;filter.SelectedIndexChanged+=(s,e)=>{appStatus=filter.SelectedIndex==0?"":Convert.ToString(filter.SelectedItem);FillGrid();};}tools.Controls.Add(filter);
  var rowActions=new FlowLayoutPanel{Dock=DockStyle.Right,Width=315,FlowDirection=FlowDirection.RightToLeft,Padding=new Padding(0,24,0,0)};tools.Controls.Add(rowActions);if(section=="students"){rowActions.Controls.Add(UI.Button("Өшіру / қалпына келтіру",(s,e)=>ArchiveSelected()));rowActions.Controls.Add(UI.Button("Өңдеу",(s,e)=>OpenSelected()));}else rowActions.Controls.Add(UI.Button("Өтінішті ашу",(s,e)=>OpenSelected()));
  grid=new DataGridView{Dock=DockStyle.Fill,BackgroundColor=Color.White,BorderStyle=BorderStyle.None,AllowUserToAddRows=false,AllowUserToDeleteRows=false,ReadOnly=true,RowHeadersVisible=false,SelectionMode=DataGridViewSelectionMode.FullRowSelect,MultiSelect=false,AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill,EnableHeadersVisualStyles=false,ColumnHeadersHeight=42,ColumnHeadersHeightSizeMode=DataGridViewColumnHeadersHeightSizeMode.DisableResizing,GridColor=UI.Line,CellBorderStyle=DataGridViewCellBorderStyle.SingleHorizontal};grid.ColumnHeadersDefaultCellStyle=new DataGridViewCellStyle{BackColor=Color.FromArgb(248,250,253),ForeColor=UI.Muted,Font=UI.Font(9),Padding=new Padding(9,0,0,0),SelectionBackColor=Color.FromArgb(248,250,253)};grid.DefaultCellStyle=new DataGridViewCellStyle{ForeColor=UI.Ink,Font=UI.Font(10),SelectionBackColor=Color.FromArgb(235,242,255),SelectionForeColor=UI.Ink,Padding=new Padding(9,0,0,0)};grid.RowTemplate.Height=54;grid.CellDoubleClick+=(s,e)=>OpenSelected();grid.KeyDown+=(s,e)=>{if(e.KeyCode==Keys.Enter){e.Handled=true;OpenSelected();}};layout.Controls.Add(grid,0,3);search.TextChanged+=(s,e)=>FillGrid();FillGrid();
 }
 Control Metrics(){var stats=(Dictionary<string,object>)Data["stats"];var p=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=5,RowCount=1,Padding=new Padding(0,0,0,12)};string[] keys={"Students","Transfers","Restorations","Reviewing","Approved"},labels={"Барлық студенттер","Ауыстыру өтініштері","Қайта қабылдау","Қарастырылуда","Мақұлданды"};for(int i=0;i<5;i++){p.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,20));var card=new Panel{Dock=DockStyle.Fill,BackColor=Color.White,Margin=new Padding(i==0?0:5,0,i==4?0:5,0),Padding=new Padding(14,10,12,10)};var label=UI.Label(labels[i],9,UI.Muted);label.Dock=DockStyle.Top;label.Height=30;var num=UI.Label(Convert.ToString(stats[keys[i]]),26,i==4?Color.FromArgb(39,142,108):UI.Ink,true);num.Dock=DockStyle.Fill;card.Controls.Add(num);card.Controls.Add(label);p.Controls.Add(card,i,0);}return p;}
 void Column(string key,string name,int weight,int min=75){grid.Columns.Add(new DataGridViewTextBoxColumn{Name=key,HeaderText=name,FillWeight=weight,MinimumWidth=min,SortMode=DataGridViewColumnSortMode.Automatic});}
 void FillGrid(){if(grid==null)return;grid.Columns.Clear();grid.Rows.Clear();string q=search.Text.Trim();
  if(section=="students"){Column("id","ID",5,45);Column("name","АТЫ-ЖӨНІ",18,170);Column("iin","ЖСН",12,130);Column("birth","ТУҒАН КҮНІ",10,115);Column("faculty","ФАКУЛЬТЕТ",17,160);Column("specialty","МАМАНДЫҚ",18,180);Column("course","КУРС",5,65);Column("group","ТОБЫ",10,100);Column("status","ОҚУ МӘРТЕБЕСІ",14,165);foreach(var s in Rows("students")){if(UI.Deleted(s)!=archived||!Match(s,q,"StudentID","FullName","IIN","FacultyName","SpecialtyName","GroupName","StudyStatus"))continue;int n=grid.Rows.Add(s["StudentID"],UI.S(s,"FullName"),UI.S(s,"IIN"),UI.Date(UI.S(s,"BirthDate")),UI.S(s,"FacultyName"),UI.S(s,"SpecialtyName"),UI.S(s,"Course"),UI.S(s,"GroupName"),UI.S(s,"StudyStatus"));grid.Rows[n].Tag=s;}}
  else{Column("id","ӨТІНІШ №",8,90);Column("name","СТУДЕНТ",18,170);Column("type","ТҮРІ",22,220);Column("date","КҮНІ",11,110);Column("reason","СЕБЕБІ",22,180);Column("status","МӘРТЕБЕСІ",18,150);foreach(var a in Rows("applications")){if((appStatus!=""&&UI.S(a,"Status")!=appStatus)||!Match(a,q,"ApplicationID","FullName","TypeName","Reason"))continue;int n=grid.Rows.Add("ӨТ-"+UI.I(a,"ApplicationID").ToString("D4"),UI.S(a,"FullName"),UI.S(a,"TypeName"),UI.Date(UI.S(a,"ApplicationDate")),UI.S(a,"Reason"),UI.S(a,"Status"));grid.Rows[n].Tag=a;grid.Rows[n].Cells["reason"].ToolTipText=UI.S(a,"Reason");grid.Rows[n].Cells["status"].Style.ForeColor=UI.S(a,"Status")=="Мақұлданды"?Color.FromArgb(37,137,102):UI.S(a,"Status")=="Қабылданбады"?Color.FromArgb(185,76,88):UI.Blue;}}
 }
 bool Match(Dictionary<string,object>r,string q,params string[]fields){return fields.Any(f=>UI.S(r,f).IndexOf(q,StringComparison.CurrentCultureIgnoreCase)>=0);}
 Dictionary<string,object>Selected(){return grid.SelectedRows.Count==0?null:grid.SelectedRows[0].Tag as Dictionary<string,object>;}
 void OpenSelected(){var row=Selected();if(row==null){MessageBox.Show("Алдымен тізімнен жазбаны таңдаңыз.");return;}if(section=="students"){if(UI.Deleted(row)){MessageBox.Show("Өңдеу үшін алдымен студентті қалпына келтіріңіз.");return;}using(var f=new StudentDialog(this,row))if(f.ShowDialog(this)==DialogResult.OK)Reload();}else{using(var f=new ApplicationDialog(this,UI.I(row,"ApplicationID")))f.ShowDialog(this);Reload();}}
 void ArchiveSelected(){var s=Selected();if(s==null){MessageBox.Show("Алдымен студентті таңдаңыз.");return;}bool restore=UI.Deleted(s);string question=UI.S(s,"FullName")+"\n\n"+(restore?"Студентті қалпына келтіресіз бе?":"Студентті өшірілгендер тізіміне көшіресіз бе? Өтініш тарихы сақталады.");if(MessageBox.Show(question,"Студенттер",MessageBoxButtons.YesNo,MessageBoxIcon.Question)!=DialogResult.Yes)return;try{Call(restore?"student.restore":"student.delete",new Dictionary<string,object>{{"StudentID",s["StudentID"]},{"Version",s["Version"]}});Reload();}catch(Exception e){UI.Error(e);}}
}
public class StudentDialog:Form {
 public StudentDialog(MainForm main,Dictionary<string,object>student){
  var s=student??new Dictionary<string,object>();var p=UI.FormLayout(this,student==null?"Жаңа студент":"Студентті өңдеу","* Міндетті өрістер. ЖСН үшін ойдан шығарылған 12 санды қолданыңыз.",760,800);
  var last=new TextBox{Text=UI.S(s,"LastName"),MaxLength=50};var first=new TextBox{Text=UI.S(s,"FirstName"),MaxLength=50};var iin=new TextBox{Text=UI.S(s,"IIN"),MaxLength=12};var email=new TextBox{Text=UI.S(s,"Email"),MaxLength=100};var phone=new TextBox{Text=UI.S(s,"Phone"),MaxLength=20};
  var birth=new DateTimePicker{Format=DateTimePickerFormat.Short,ShowCheckBox=true,MinDate=new DateTime(1900,1,1),MaxDate=Office.Today,Checked=false};DateTime dob;if(DateTime.TryParse(UI.S(s,"BirthDate"),out dob)){birth.Value=dob;birth.Checked=true;}
  var faculty=UI.Combo(main.Rows("faculties"),"FacultyID","FacultyName",UI.I(s,"FacultyID"));var specialty=UI.Combo(main.Rows("specialties").Where(sp=>UI.I(sp,"FacultyID")==UI.I(s,"FacultyID")),"SpecialtyID","SpecialtyName",UI.I(s,"SpecialtyID"));var group=UI.Combo(main.Rows("groups").Where(g=>UI.I(g,"SpecialtyID")==UI.I(s,"SpecialtyID")),"GroupID","GroupName",UI.I(s,"GroupID"));
  faculty.SelectedIndexChanged+=(sender,e)=>{UI.Fill(specialty,main.Rows("specialties").Where(sp=>UI.I(sp,"FacultyID")==UI.Selected(faculty)),"SpecialtyID","SpecialtyName");UI.Fill(group,new List<Dictionary<string,object>>(),"GroupID","GroupName");};specialty.SelectedIndexChanged+=(sender,e)=>UI.Fill(group,main.Rows("groups").Where(g=>UI.I(g,"SpecialtyID")==UI.Selected(specialty)),"GroupID","GroupName");
  var course=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList};course.Items.Add(new Choice(0,"Таңдаңыз"));for(int n=1;n<=6;n++)course.Items.Add(new Choice(n,n+"-курс"));course.SelectedIndex=student==null?1:UI.I(s,"Course");
  var study=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList};study.Items.Add("Таңдаңыз");study.Items.AddRange(Office.StudyStatuses);study.SelectedIndex=student==null?1:Math.Max(0,Array.IndexOf(Office.StudyStatuses,UI.S(s,"StudyStatus"))+1);
  UI.FieldGrid(p,"Тегі *",last,"Аты *",first,"ЖСН *",iin,"Туған күні *",birth,"Факультеті *",faculty,"Мамандығы *",specialty,"Курсы *",course,"Тобы *",group,"Оқу мәртебесі *",study,"Email",email,"Телефон",phone);
  UI.Buttons(p,UI.Button("Сақтау",(sender,e)=>{try{var d=new Dictionary<string,object>{{"LastName",last.Text},{"FirstName",first.Text},{"IIN",iin.Text},{"BirthDate",birth.Checked?birth.Value.ToString("yyyy-MM-dd"):""},{"Email",email.Text},{"Phone",phone.Text},{"SpecialtyID",UI.Selected(specialty)},{"GroupID",UI.Selected(group)},{"Course",UI.Selected(course)},{"StudyStatus",Convert.ToString(study.SelectedItem)}};if(student!=null){d["StudentID"]=s["StudentID"];d["Version"]=s["Version"];}main.Call(student==null?"student.create":"student.update",d);DialogResult=DialogResult.OK;Close();}catch(Exception ex){UI.Error(ex);}},true),UI.Button("Бас тарту",(sender,e)=>Close()));
 }
}
public class ApplicationDialog:Form {
 readonly MainForm main;readonly int id;
 public ApplicationDialog(MainForm owner,int applicationId){main=owner;id=applicationId;Render();}
 void Render(){
  Controls.Clear();var a=main.Rows("applications").First(x=>UI.I(x,"ApplicationID")==id);var p=UI.FormLayout(this,"Өтініш №"+id,UI.S(a,"FullName"),660,800);
  UI.Add(p,UI.Label(UI.S(a,"TypeName"),12,UI.Ink,true),43);UI.Add(p,UI.Label("Күні: "+UI.Date(UI.S(a,"ApplicationDate"))+"   ·   "+UI.S(a,"Status"),10,UI.Muted),32);
  var reason=new TextBox{Multiline=true,ReadOnly=true,Text=UI.S(a,"Reason"),BackColor=Color.White,ScrollBars=ScrollBars.Vertical};UI.Field(p,"Өтініш себебі",reason,95);
  if(!Convert.ToBoolean(a["StudentDeleted"])){var status=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList};status.Items.AddRange(Office.Statuses);status.SelectedItem=UI.S(a,"Status");var comment=new TextBox{Multiline=true,MaxLength=255,ScrollBars=ScrollBars.Vertical};UI.Field(p,"Жаңа мәртебе",status);UI.Field(p,"Түсініктеме (қабылдамау себебі міндетті)",comment,83);
   UI.Buttons(p,UI.Button("Мәртебені сақтау",(s,e)=>{try{if(Convert.ToString(status.SelectedItem)==UI.S(a,"Status"))throw new AppError("Басқа мәртебені таңдаңыз.");main.Call("application.status",new Dictionary<string,object>{{"ApplicationID",id},{"Version",a["Version"]},{"Status",Convert.ToString(status.SelectedItem)},{"Comment",comment.Text}});main.Data=(Dictionary<string,object>)main.Call("snapshot",new Dictionary<string,object>());Render();}catch(Exception ex){UI.Error(ex);}},true));
  }else UI.Add(p,UI.Label("Студент өшірілген. Өңдеу үшін оны қалпына келтіріңіз.",10,Color.FromArgb(184,129,47)),60);
  var details=main.Rows("applicationDetails").FirstOrDefault(x=>UI.I(x,"ApplicationID")==id);
  if(!Convert.ToBoolean(a["StudentDeleted"])&&!new[]{"Мақұлданды","Қабылданбады"}.Contains(UI.S(a,"Status")))UI.Buttons(p,UI.Button(details==null?"Мәліметтерді толықтыру":"Мәліметтерді өңдеу",(s,e)=>{using(var edit=new FullApplicationDialog(main,a))if(edit.ShowDialog(this)==DialogResult.OK){main.Data=(Dictionary<string,object>)main.Call("snapshot",new Dictionary<string,object>());Render();}}));
  else UI.Add(p,UI.Label("Өңдеу үшін мәртебені «Жаңа» етіп өзгертіңіз.",9,UI.Muted),35);
  if(details!=null){
   UI.Buttons(p,UI.Button("Басып шығару",(s,e)=>ApplicationPrinting.Preview(main,id,this),true));
   var summary=String.Join(Environment.NewLine,Office.ApplicationFields.Where(f=>UI.S(details,f.Name)!="").Select(f=>f.Label+": "+UI.S(details,f.Name)));
   UI.Field(p,"Өтініш мәліметтері",new TextBox{Multiline=true,ReadOnly=true,Text=summary,ScrollBars=ScrollBars.Vertical,BackColor=Color.White},210);
  }else UI.Add(p,UI.Label("Басып шығару үшін өтініш мәліметтерін толықтырыңыз.",10,UI.Muted),45);
  UI.Add(p,UI.Label("Шешімдер тарихы",12,UI.Ink,true),36);
  var history=main.Rows("decisions").Where(d=>UI.I(d,"ApplicationID")==id).Select(d=>UI.Date(UI.S(d,"DecisionDate"))+" · "+UI.S(d,"DecisionStatus")+" · "+UI.S(d,"EmployeeName")+Environment.NewLine+UI.S(d,"Comment"));
  UI.Add(p,new TextBox{Multiline=true,ReadOnly=true,Text=String.Join(Environment.NewLine+Environment.NewLine,history),BackColor=Color.White,ScrollBars=ScrollBars.Vertical},135);
 }
}
