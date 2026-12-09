using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Text;
using StudentOffice;
class Api {
 static void Main(){
  Console.InputEncoding=new UTF8Encoding(false);Console.OutputEncoding=new UTF8Encoding(false);
  try {
   var request=Office.Json.Deserialize<Dictionary<string,object>>(Console.In.ReadToEnd());
   var data=request.ContainsKey("data")?(Dictionary<string,object>)request["data"]:new Dictionary<string,object>();
   string token=request.ContainsKey("session")?Convert.ToString(request["session"]):null;
   var result=new Office().Run(Convert.ToString(request["action"]),data,token);
   Console.Write(Office.Json.Serialize(new{ok=true,data=result}));
  }catch(AppError e){Console.Write(Office.Json.Serialize(new{ok=false,status=e.Status,error=e.Message}));}
  catch(SqlException e){Console.Error.WriteLine("SQL error "+e.Number);Console.Write(Office.Json.Serialize(new{ok=false,status=e.Number==2601||e.Number==2627?409:500,error=e.Number==2601||e.Number==2627?"Мұндай жазба бұрын тіркелген.":"SQL Server-ді және база жаңартуын тексеріңіз."}));}
  catch(Exception e){Console.Error.WriteLine(e.GetType().Name);Console.Write(Office.Json.Serialize(new{ok=false,status=500,error="Сервер қатесі. Қосылымды тексеріп, қайта көріңіз."}));}
 }
}
