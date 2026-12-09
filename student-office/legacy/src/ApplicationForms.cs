using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Printing;
using System.Linq;
using System.Windows.Forms;
using StudentOffice;

public class FullApplicationDialog:Form {
 public FullApplicationDialog(MainForm main,Dictionary<string,object>application=null){
  var a=application??new Dictionary<string,object>();bool editing=application!=null;
  var saved=main.Rows("applicationDetails").FirstOrDefault(x=>UI.I(x,"ApplicationID")==UI.I(a,"ApplicationID"));
  var d=saved??new Dictionary<string,object>();
  var p=UI.FormLayout(this,editing?"Өтініш мәліметтерін өңдеу":"Жаңа өтініш","* Міндетті өрістер. Университет атауын толық жазыңыз.",780,850);
  var student=UI.Combo(main.Rows("students").Where(s=>!UI.Deleted(s)),"StudentID","FullName",UI.I(a,"StudentID"));
  var type=UI.Combo(main.Rows("types"),"TypeID","TypeName",UI.I(a,"TypeID"));
  student.Enabled=type.Enabled=!editing;
  var date=new DateTimePicker{Format=DateTimePickerFormat.Short,MinDate=new DateTime(1900,1,1),MaxDate=Office.Today,Value=editing?DateTime.Parse(UI.S(a,"ApplicationDate")):Office.Today};
  UI.Field(p,"Студент *",student);UI.Field(p,"Өтініш түрі *",type);UI.Field(p,"Өтініш күні *",date);
  var summary=UI.Label("",10,UI.Muted);UI.Add(p,summary,50);
  var recipientOffice=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,DropDownWidth=950};
  recipientOffice.Items.Add("Жоғары мектепті немесе институтты таңдаңыз");
  recipientOffice.Items.AddRange(Office.RecipientOffices);
  recipientOffice.Items.Add("Басқа басшы / қолмен енгізу");
  var selectedOffice=Office.RecipientOffices.FirstOrDefault(o=>o.Name==UI.S(d,"RecipientName")&&o.Position==UI.S(d,"RecipientPosition"));
  recipientOffice.SelectedIndex=selectedOffice!=null?Array.IndexOf(Office.RecipientOffices,selectedOffice)+1:UI.S(d,"RecipientName")!=""||UI.S(d,"RecipientPosition")!=""?recipientOffice.Items.Count-1:0;
  var controls=new Dictionary<string,Control>();string section="";
  foreach(var f in Office.ApplicationFields){
   if(section!=f.Section){section=f.Section;UI.Add(p,UI.Label(section,13,UI.Ink,true),45);}
   if(f.Name=="RecipientPosition")UI.Field(p,"AIU: жоғары мектеп / институт",recipientOffice);
   Control input;
   if(new[]{"course","language","funding"}.Contains(f.Kind)){
    var combo=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList};
    combo.Items.Add("");combo.Items.AddRange(f.Kind=="course"?new[]{"1","2","3","4","5","6"}:f.Kind=="language"?new[]{"Қазақша","Орысша","Ағылшынша"}:new[]{"Ақылы","Мемлекеттік грант","Басқа грант"});
    combo.SelectedItem=UI.S(d,f.Name);if(combo.SelectedIndex<0)combo.SelectedIndex=0;input=combo;
   }else if(f.Kind=="date"){
    var picker=new DateTimePicker{Format=DateTimePickerFormat.Short,MinDate=new DateTime(1900,1,1),MaxDate=Office.Today,ShowCheckBox=true,Checked=false};
    DateTime parsed;if(DateTime.TryParse(UI.S(d,f.Name),out parsed)){picker.Value=parsed;picker.Checked=true;}input=picker;
   }else{
    var box=new TextBox{Text=UI.S(d,f.Name),MaxLength=f.Max,Multiline=f.Kind=="textarea",ScrollBars=f.Kind=="textarea"?ScrollBars.Vertical:ScrollBars.None};
    if(f.Kind=="university"){box.AutoCompleteMode=AutoCompleteMode.SuggestAppend;box.AutoCompleteSource=AutoCompleteSource.CustomSource;box.AutoCompleteCustomSource.AddRange(main.Rows("universities").Select(u=>UI.S(u,"UniversityName")).ToArray());}
    input=box;
   }
   controls[f.Name]=input;
   UI.Field(p,f.Label+(f.Required?" *":f.Section=="Қайта қабылдау деректері"?" (қайта қабылдауда міндетті)":""),input,f.Kind=="textarea"?100:42);
  }
  ((TextBox)controls["RecipientUniversity"]).ReadOnly=true;
  var reason=new TextBox{Text=UI.S(a,"Reason"),Multiline=true,MaxLength=500,ScrollBars=ScrollBars.Vertical};UI.Field(p,"Өтініш себебі *",reason,110);
  bool setting=false,defaulted=saved!=null;bool? previousOwn=null;
  Action sync=()=>{
   if(setting)return;setting=true;
   try{
    var chosenType=main.Rows("types").FirstOrDefault(x=>UI.I(x,"TypeID")==UI.Selected(type));
    string kind=Office.ApplicationKind(chosenType==null?"":UI.S(chosenType,"TypeName"));
    foreach(var f in Office.ApplicationFields.Where(x=>x.Section=="Қайта қабылдау деректері"))controls[f.Name].Enabled=chosenType!=null&&kind=="restoration";
    if(chosenType!=null&&!defaulted){
     controls[kind=="incoming"||kind=="restoration"?"TargetUniversity":"SourceUniversity"].Text=Office.ApplicationDefaults["University"];
     if(kind=="internal")controls["TargetUniversity"].Text=Office.ApplicationDefaults["University"];defaulted=true;
    }
    controls["RecipientUniversity"].Text=controls[kind=="outgoing"?"SourceUniversity":"TargetUniversity"].Text;
    bool own=String.Equals(controls["RecipientUniversity"].Text.Trim(),Office.ApplicationDefaults["University"],StringComparison.OrdinalIgnoreCase);
    if(previousOwn.HasValue&&previousOwn.Value&&!own&&recipientOffice.SelectedItem is RecipientOffice){
     controls["RecipientName"].Text="";controls["RecipientPosition"].Text="";recipientOffice.SelectedIndex=0;
    }
    recipientOffice.Enabled=own;var office=own?recipientOffice.SelectedItem as RecipientOffice:null;
    ((TextBox)controls["RecipientName"]).ReadOnly=((TextBox)controls["RecipientPosition"]).ReadOnly=office!=null;
    if(office!=null){controls["RecipientName"].Text=office.Name;controls["RecipientPosition"].Text=office.Position;}
    previousOwn=own;
   }finally{setting=false;}
  };
  Action loadStudent=()=>{
   var s=main.Rows("students").FirstOrDefault(x=>UI.I(x,"StudentID")==UI.Selected(student));
   summary.Text=s==null?"Студентті таңдаңыз.":UI.S(s,"FullName")+" · ЖСН: "+UI.S(s,"IIN")+" · "+UI.Date(UI.S(s,"BirthDate"));
   if(s==null)return;
   if(saved==null){
    string[] targets={"StudentPhone","StudentEmail","SourceFaculty","SourceSpecialty","SourceCourse","SourceGroup"},sources={"Phone","Email","FacultyName","SpecialtyName","Course","GroupName"};
    for(int i=0;i<targets.Length;i++)controls[targets[i]].Text=UI.S(s,sources[i]);
   }
  };
  student.SelectedIndexChanged+=(s,e)=>loadStudent();type.SelectedIndexChanged+=(s,e)=>sync();
  recipientOffice.SelectedIndexChanged+=(s,e)=>{
   if(setting)return;
   if(recipientOffice.SelectedIndex==0){controls["RecipientName"].Text="";controls["RecipientPosition"].Text="";}
   sync();
  };
  controls["SourceUniversity"].TextChanged+=(s,e)=>sync();controls["TargetUniversity"].TextChanged+=(s,e)=>sync();loadStudent();sync();
  UI.Buttons(p,UI.Button(editing?"Сақтау":"Тіркеу",(sender,e)=>{
   try{
    var values=new Dictionary<string,object>{{"StudentID",UI.Selected(student)},{"TypeID",UI.Selected(type)},{"ApplicationDate",date.Value.ToString("yyyy-MM-dd")},{"Reason",reason.Text}};
    foreach(var f in Office.ApplicationFields){
     var control=controls[f.Name];var picker=control as DateTimePicker;
     values[f.Name]=picker==null?control.Text:picker.Checked?picker.Value.ToString("yyyy-MM-dd"):"";
    }
    var office=recipientOffice.Enabled?recipientOffice.SelectedItem as RecipientOffice:null;
    values["RecipientOfficeID"]=office==null?"":office.Id;
    if(editing){values["ApplicationID"]=a["ApplicationID"];values["Version"]=a["Version"];}
    main.Call(editing?"application.update":"application.create",values);DialogResult=DialogResult.OK;Close();
   }catch(Exception ex){UI.Error(ex);}
  },true),UI.Button("Бас тарту",(s,e)=>Close()));
 }
}
public static class ApplicationPrinting {
 public static void Preview(MainForm main,int id,IWin32Window owner){
  try{
   var data=(Dictionary<string,object>)main.Call("application.document",new Dictionary<string,object>{{"ApplicationID",id}});
   string content=Convert.ToString(data["text"]);int offset=0;
   using(var document=new PrintDocument())using(var font=new Font("Times New Roman",12)){
    document.DocumentName="Өтініш ӨТ-"+id.ToString("D4");
    document.DefaultPageSettings.PaperSize=new PaperSize("A4",827,1169);
    document.DefaultPageSettings.Margins=new Margins(79,79,71,71);
    document.BeginPrint+=(s,e)=>offset=0;
    document.PrintPage+=(s,e)=>{
     string remaining=content.Substring(offset);int characters,lines;
     using(var format=new StringFormat(StringFormatFlags.LineLimit)){
      var bounds=new RectangleF(e.MarginBounds.X,e.MarginBounds.Y,e.MarginBounds.Width,e.MarginBounds.Height);
      e.Graphics.MeasureString(remaining,font,bounds.Size,format,out characters,out lines);
      if(characters<1){e.Cancel=true;return;}
      e.Graphics.DrawString(remaining.Substring(0,characters),font,Brushes.Black,bounds,format);
      offset+=characters;e.HasMorePages=offset<content.Length;
     }
    };
    using(var preview=new PrintPreviewDialog{Document=document,Width=1000,Height=800})preview.ShowDialog(owner);
   }
  }catch(Exception ex){MessageBox.Show(ex.Message,"Басып шығару",MessageBoxButtons.OK,MessageBoxIcon.Warning);}
 }
}
