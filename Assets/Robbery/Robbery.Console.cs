#if UNITY_EDITOR || DEBUG
using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.InputSystem;

namespace RobAndRepeat
{
    internal sealed class DebugSettings
    {
        internal static DebugSettings Current;
        internal bool NoCops, NoAlerts, NoHeat, Freeze, Ignore, Invisible, God, Fly, Stamina, Ammo, Tools, Bypass, HideHud;
        internal float Speed=1, Rate=1;
        internal readonly HashSet<string> Layers=new();
        internal bool Silent => NoAlerts || Ignore || Invisible;
    }

    public sealed partial class Robbery
    {
        const string DevHint="Development console";
        DebugSettings debug=new();
        Keyboard typing;
        [SerializeField] bool blockedBeforeReload;
        bool consoleOpen;
        string line="", draft="";
        readonly List<string> history=new(), output=new();
        int historyIndex;
        Vector3 landing;
        sealed class Command
        {
            internal string Usage, Description, Name;
            internal bool Changes;
            internal Func<string,string> Run;
        }
        readonly List<Command> registry=new();
        void Add(string usage,string description,bool changes,Func<string,string> run)
        {
            registry.Add(new Command { Usage=usage,Name=usage.Split('<')[0].Trim(),Description=description,Changes=changes,Run=run });
        }

        static float Number(string arg,float min,float max)
        {
            if (float.TryParse(arg,NumberStyles.Float,CultureInfo.InvariantCulture,out float value) && value>=min && value<=max) return value;
            throw new ArgumentException($"Enter a number from {min} to {max}");
        }
        static int CountArg(string arg,int min,int max)
        {
            if (int.TryParse(arg,out int value) && value>=min && value<=max) return value;
            throw new ArgumentException($"Enter a whole number from {min} to {max}");
        }
        static bool Switch(string arg,bool current) => arg switch
        {
            "on" or "infinite"=>true,"off" or "normal"=>false,""=>!current,
            _=>throw new ArgumentException("Use on or off")
        };
        static string State(bool on)=>on?"on":"off";
        Store Shop => store ? store : throw new ArgumentException("Enter a job first");
        void RegisterCommands()
        {
            Add("help <filter>","List commands or search by name",false,a=>{
                int count=0;
                foreach(var c in registry) if(c.Name.Contains(a)){LogLine(c.Usage+"   "+c.Description); count++;}
                return count+" commands   •   Page Up / Down to scroll";
            });
            Add("status","Show active overrides and save eligibility",false,a=>Summary());
            Add("clear","Clear console output",false,a=>{output.Clear();return "";});
            Add("cops <on|off>","Toggle cop response and dismiss active cops when off",true,a=>{
                debug.NoCops=!Switch(a,!debug.NoCops);
                if(debug.NoCops && store) store.DismissCops();
                return State(!debug.NoCops);
            });
            Add("alerts <on|off>","Toggle perception and crime alerts",true,a=>{
                debug.NoAlerts=!Switch(a,!debug.NoAlerts); Quiet(); return State(!debug.NoAlerts);
            });
            Add("wanted <on|off>","Toggle Heat accumulation and clear Heat when off",true,a=>{
                debug.NoHeat=!Switch(a,!debug.NoHeat); if(debug.NoHeat && store) SetHeat(0); return State(!debug.NoHeat);
            });
            Add("heat <0-5>","Set Heat immediately",true,a=>SetHeat(CountArg(a,0,5)));
            Add("ai freeze <on|off>","Pause actor decisions and movement",true,a=>State(debug.Freeze=Switch(a,debug.Freeze)));
            Add("ai ignore <on|off>","Make actors ignore the player",true,a=>{
                debug.Ignore=Switch(a,debug.Ignore); Quiet();return State(debug.Ignore);
            });
            Add("ai reset","Restore perception and movement and clear pursuit",true,a=>{
                debug.Freeze=debug.Ignore=debug.Invisible=debug.NoAlerts=false;return SetHeat(0);
            });
            Add("spawn cop <count>","Place nearby cops up to the patrol limit",true,a=>{
                if(debug.NoCops) throw new ArgumentException("Enable cops first");
                return Shop.DebugSpawn(true,CountArg(a,1,8));
            });
            Add("resistance <fists|knife|pistol>","Give the nearest calm civilian a concealed weapon or fighting stance",true,a=>
                Shop.DebugResistance(a switch {
                    "fists"=>WeaponType.Fists,"knife"=>WeaponType.Knife,"pistol"=>WeaponType.Pistol,
                    _=>throw new ArgumentException("Use resistance fists, knife or pistol")
                }));
            Add("spawn customer <count>","Add customers on local shop routes",true,a=>Shop.DebugSpawn(false,CountArg(a,1,16)));
            Add("god <on|off>","Toggle damage immunity",true,a=>State(debug.God=Switch(a,debug.God)));
            Add("invisible <on|off>","Suppress player detection",true,a=>{
                debug.Invisible=Switch(a,debug.Invisible); Quiet();return State(debug.Invisible);
            });
            Add("noclip <on|off>","Fly with WASD, Space and Ctrl",true,a=>Flight(Switch(a,debug.Fly)));
            Add("stamina <infinite|normal>","Toggle unlimited sprint",true,a=>State(debug.Stamina=Switch(a,debug.Stamina)));
            Add("ammo <infinite|normal>","Fire without consuming ammunition",true,a=>State(debug.Ammo=Switch(a,debug.Ammo)));
            Add("speed <0.1-10>","Scale player movement",true,a=>(debug.Speed=Number(a,.1f,10)).ToString());
            Add("heal","Restore health",true,a=>{Health=MaxHealth;SyncHeartbeat();return "Full health";});
            Add("items <filter>","List item names and IDs, optionally filtered",false,ListItems);
            Add("give <name or ID> <count>","Use a full item name or ID and optional quantity. Try give jewelry pouch 1",true,Give);
            Add("clear inventory","Empty the backpack",true,a=>{while(bag.Count>0) bag.Discard(bag.Count-1);return "Backpack empty";});
            Add("unlock all","Unlock existing door and safe puzzles for this job",true,a=>{
                _=Shop;foreach(var s in GetComponents<Store>()) s.DebugUnlock();return "Unlocked";
            });
            Add("locks <on|off>","Toggle lock requirements",true,a=>State(!(debug.Bypass=!Switch(a,!debug.Bypass))));
            Add("tp <bank|vault|corner|market|jewelry>","Teleport in San Rosario",true,Teleport);
            Add("restart","Reload the current location",true,a=>{career.DebugTainted=true;Restart();return "Restarting";});
            Add("time <0.05-4>","Set simulation speed when playing",true,a=>(debug.Rate=Number(a,.05f,4)).ToString());
            Add("show <vision|hearing|paths|colliders|states|loot|fps>","Toggle a diagnostic layer",false,a=>{
                if(a is not ("vision" or "hearing" or "paths" or "colliders" or "states" or "loot" or "fps")) throw new ArgumentException("See help show");
                if(debug.Layers.Remove(a)) return a+" off";
                debug.Layers.Add(a); return a+" on";
            });
            Add("hud <on|off>","Toggle gameplay HUD",false,a=>State(!(debug.HideHud=!Switch(a,!debug.HideHud))));
            Add("preset <explore|stealth|combat|robbery|normal>","Apply a testing setup",true,Preset);
            Add("reset cheats","Restore normal rules and clear diagnostic layers",true,a=>Preset("normal"));
        }
        string Summary()
        {
            var d=debug;
            return $"Cops {State(!d.NoCops)}  Alerts {State(!d.NoAlerts)}  Wanted {State(!d.NoHeat)}  Heat {(int)(store?store.Dispatch.Heat:0)}  Speed {d.Speed}  Time {d.Rate}  Save {(career.DebugTainted?"blocked":"allowed")}";
        }
        internal string ExecuteDebug(string input)
        {
            if(registry.Count==0) RegisterCommands();
            DebugSettings.Current=debug;
            string cmd=string.Join(" ",input.ToLowerInvariant().Split(' ',StringSplitOptions.RemoveEmptyEntries));
            foreach(var c in registry)
            {
                if(cmd!=c.Name && !(c.Usage.Contains("<") && cmd.StartsWith(c.Name+" ",StringComparison.Ordinal))) continue;
                try
                {
                    string result=c.Run(cmd.Substring(c.Name.Length).Trim());
                    if(c.Changes) blockedBeforeReload=career.DebugTainted=true;
                    if(!consoleOpen && mode==ScreenMode.Playing) Time.timeScale=debug.Rate;
                    return result;
                }
                catch(ArgumentException e){return "Error  "+e.Message;}
            }
            return "Unknown command   Try help";
        }

        int scroll;
        void LogLine(string s)
        {
            if(output.Count>=100) output.RemoveAt(0);
            output.Add(s);scroll=0;
        }
        void TypeChar(char c)
        {
            if(c>=' ' && c<127 && c!='`' && c!='~' && line.Length<90) line+=c;
        }
        void CloseConsole()
        {
            if(menuClick) menuClick.Play();
            if(store) store.PauseTaser(false);
            if(typing!=null) typing.onTextInput-=TypeChar;
            typing=null;consoleOpen=false;
            Time.timeScale=debug.Rate;
            ApplyCursor();
            if(hasFocus) CapturePointer();
        }
        internal bool ConsoleInput(Keyboard k)
        {
            if(k.backquoteKey.wasPressedThisFrame || consoleOpen && k.escapeKey.wasPressedThisFrame)
            {
                if(consoleOpen) CloseConsole();
                else if(mode==ScreenMode.Playing && FullscreenActivity==null)
                {
                    if(registry.Count==0) RegisterCommands();
                    if(menuClick) menuClick.Play();
                    if(store) { store.PauseTaser(true);store.StopDial(); }
                    typing=k;k.onTextInput+=TypeChar;
                    consoleOpen=true;line=draft="";historyIndex=history.Count;scroll=0;
                    Time.timeScale=0;Cursor.lockState=CursorLockMode.None;Cursor.visible=true;
                }
                return true;
            }
            if(!consoleOpen) return false;
            if(k.backspaceKey.wasPressedThisFrame && line.Length>0) line=line.Substring(0,line.Length-1);
            if(k.pageUpKey.wasPressedThisFrame) scroll=Math.Min(Math.Max(0,output.Count-1),scroll+6);
            if(k.pageDownKey.wasPressedThisFrame) scroll=Math.Max(0,scroll-6);
            if(k.upArrowKey.wasPressedThisFrame || k.downArrowKey.wasPressedThisFrame)
            {
                if(historyIndex==history.Count) draft=line;
                historyIndex=Mathf.Clamp(historyIndex+(k.upArrowKey.wasPressedThisFrame?-1:1),0,history.Count);
                line=historyIndex==history.Count?draft:history[historyIndex];
            }
            if(k.tabKey.wasPressedThisFrame && Suggestion() is Command c && line.Length<=c.Name.Length)
                line=c.Name+(c.Usage.Contains("<")?" ":"");
            if((k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame) && line.Trim().Length>0)
            {
                if(history.Count>=40) history.RemoveAt(0);
                history.Add(line);historyIndex=history.Count;
                LogLine("> "+line);string answer=ExecuteDebug(line);
                if(answer.Length>0) LogLine(answer);
                draft=line="";
            }
            return true;
        }
        Command Suggestion()
        {
            if(line.Length==0) return null;
            foreach(var c in registry) if(c.Name.StartsWith(line,StringComparison.OrdinalIgnoreCase)) return c;
            foreach(var c in registry) if(line.StartsWith(c.Name+" ",StringComparison.OrdinalIgnoreCase)) return c;
            return null;
        }
        void DrawConsole(float w,float h)
        {
            if(Event.current.type!=EventType.Repaint) return;
            float x=-w+28,y=-h+22,width=w*2-56;
            int rows=Mathf.Clamp((int)((h-50)/22),3,14);
            Panel(-w,-h,w*2,126+rows*22,new Color(.025f,.032f,.04f,.96f));
            void Write(string s,Color color,int size=15)=>Text(x,y,width,22,s,size,color,TextAnchor.MiddleLeft);
            Write(DevHint+"     /     "+Summary(),Color.cyan);y+=32;
            for(int i=output.Count-scroll-rows;i<output.Count-scroll;i++,y+=22)
                if(i>=0) Write(output[i],output[i].StartsWith("Error")?Color.red:Color.white);
            Panel(x-6,y,width,32,new Color(1,1,1,.09f));y+=4;
            Write("> "+line+"_",Color.white,18);y+=34;
            var c=Suggestion();
            Write(c==null?"help   Commands       Tab   Complete       ↑ ↓   History       Esc   Close":c.Usage+"     "+c.Description,Color.gray);
        }
    }
}
#endif
