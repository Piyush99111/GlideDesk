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
            if(Planner.Endpoint("Gemini")!="https://generativelanguage.googleapis.com/v1beta/openai/chat/completions")return 5;
            if(!new Uri(Planner.Endpoint("Ollama")).IsLoopback)return 6;
            try{Planner.Endpoint("other");return 7;}catch(ArgumentException){}
            using(var stream=new System.IO.MemoryStream(Convert.FromBase64String(Desktop.Sample())))
            using(var b=new Bitmap(stream))if(b.GetPixel(128,128).B<240 || b.GetPixel(128,128).R>20)return 8;
            string[] shortcuts={"next tab","previous tab","new tab","zoom in","zoom out","reset zoom","find on page",
                "scroll down","scroll up","page up","page down","go to top","go to bottom"};
            foreach(var phrase in shortcuts){
                var match=Shortcut.Match(phrase);
                if(match==null || !match.Allowed("Chrome") || match.Keys.Length==0)return 9;
                if(match.BrowserOnly && match.Allowed("notepad"))return 10;
            }
            foreach(var phrase in new[]{"next tab and send","press enter","type hello","next tab\nzoom out","close tab","^t",""})
                if(Shortcut.Match(phrase)!=null)return 11;
            if(Shortcut.Match("  NEXT   tab. ").Keys!="^{TAB}" || Shortcut.Match("page down").Keys!="{PGDN}")return 12;
            if(Shortcut.Match("new tab").Allowed("fakechrome") || !Shortcut.Match("scroll up").Allowed("notepad"))return 13;
            if(Desktop.Interpret("Hey Glide, next tab.",true,0.9f)!="next tab" ||
               Desktop.Interpret("new tab",true,1)!="" || Desktop.Interpret("next tab",false,0.2f)!="" ||
               Desktop.Interpret("stop",true,0.1f)!="stop")return 14;
            if(Shortcut.Match("new tab").Automatic("chrome") || Shortcut.Match("page up").Automatic("cmd") ||
               !Shortcut.Match("next tab").Automatic("msedge"))return 15;
            if(Planner.ValidModel("OpenAI","paid") || Planner.ValidModel("Gemini","other") ||
               Planner.ValidModel("Ollama","foo:cloud") || !Planner.ValidModel("Ollama","qwen3-vl:4b"))return 17;
            return 0;
        }catch(Exception){return 4;}
    }
}
