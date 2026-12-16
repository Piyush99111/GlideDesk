using System;
using System.Drawing;
using System.Web.Script.Serialization;

static class Tests {
    public static int Run(){
        try{
            var j=new JavaScriptSerializer();
            var good=@"{""action"":""point"",""reason"":""File"",""x"":1000,""y"":0}";
            string reply=j.Serialize(new {choices=new[]{new {message=new {content=good}}}});
            if(Planner.Decode(reply).Target(new Rectangle(-500,7,500,900))!=new Point(-1,7))return 1;
            foreach(string bad in new[]{good.Replace("1000","1001"),good.Replace("1000","-1"),
                good.Replace("point","shell"),@"{""action"":""click"",""reason"":""x""}",
                @"{""action"":""key"",""reason"":""x"",""value"":""win+r""}",
                @"{""action"":""type"",""reason"":""x"",""value"":""yes\n""}"}){
                try{Step.Parse(bad);return 2;}catch(FormatException){}
            }
            var body=Planner.Body("mock","test","AAAA",true);
            if(!body.Contains("GUIDE") || !body.Contains("base64,AAAA"))return 3;
            return 0;
        }catch(Exception){return 4;}
    }
}
