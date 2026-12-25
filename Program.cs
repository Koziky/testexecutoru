using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text.Json;
using Microsoft.Web.WebView2.WinForms;

namespace KozyExecutor;
internal static class Program { [STAThread] static void Main(){ApplicationConfiguration.Initialize();Application.Run(new MainWindow());} }

public sealed class MainWindow : Form
{
    [DllImport("user32.dll")] static extern bool ReleaseCapture();
    [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr h,int m,int w,int l);
    private readonly WebView2 web = new(){Dock=DockStyle.Fill,Visible=false};
    private readonly Panel splash=new(){Dock=DockStyle.Fill,BackColor=Color.FromArgb(35,62,175)};
    private readonly Label splashLabel=new(){Dock=DockStyle.Fill,Text="KOZY\n\nLoading workspace...",Font=new Font("Segoe UI",32,FontStyle.Bold),ForeColor=Color.White,TextAlign=ContentAlignment.MiddleCenter};
    private readonly ProgressBar progress=new(){Dock=DockStyle.Bottom,Height=5,Style=ProgressBarStyle.Marquee};
    private readonly string settingsFile=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"KozyExecutor","window.json");
    private readonly QuorumBridge quorum=new();
    private bool allowClose,ready;
    private const int WM_NCHITTEST=0x84,HTBOTTOMRIGHT=17;
    public MainWindow()
    {
        Text="KozyExecutor";FormBorderStyle=FormBorderStyle.None;StartPosition=FormStartPosition.CenterScreen;BackColor=Color.FromArgb(15,16,24);MinimumSize=new Size(760,500);Size=new Size(1180,740);
        try{if(File.Exists(settingsFile)){var size=JsonSerializer.Deserialize<SizeState>(File.ReadAllText(settingsFile));if(size!=null)Size=new Size(Math.Clamp(size.Width,760,2000),Math.Clamp(size.Height,500,1300));}}catch{}
        splash.Controls.Add(splashLabel);splash.Controls.Add(progress);Controls.Add(web);Controls.Add(splash);
        Shown+=async (_,_)=>await StartWeb();
        Resize+=(_,_)=>{Rounded();if(WindowState==FormWindowState.Normal)SaveSize();};
        FormClosing+=(_,e)=>{if(!allowClose&&ready){e.Cancel=true;_ = web.CoreWebView2.ExecuteScriptAsync("window.kozyConfirmClose?.()");return;}if(!allowClose&&MessageBox.Show("Close KozyExecutor?","Confirm",MessageBoxButtons.YesNo)!=DialogResult.Yes){e.Cancel=true;return;}SaveSize();};
        Rounded();
    }
    protected override void WndProc(ref Message m){base.WndProc(ref m);if(m.Msg==WM_NCHITTEST&&WindowState==FormWindowState.Normal){var p=PointToClient(Cursor.Position);if(p.X>ClientSize.Width-25&&p.Y>ClientSize.Height-25)m.Result=(IntPtr)HTBOTTOMRIGHT;}}
    private void SaveSize(){try{Directory.CreateDirectory(Path.GetDirectoryName(settingsFile)!);File.WriteAllText(settingsFile,JsonSerializer.Serialize(new SizeState(Width,Height)));}catch{}}
    private void Rounded(){if(Width<30||Height<30)return;if(WindowState==FormWindowState.Maximized){Region=null;return;}using var path=new GraphicsPath();int r=22;path.AddArc(0,0,r,r,180,90);path.AddArc(Width-r,0,r,r,270,90);path.AddArc(Width-r,Height-r,r,r,0,90);path.AddArc(0,Height-r,r,r,90,90);path.CloseFigure();var old=Region;Region=new Region(path);old?.Dispose();}
    private async Task Notify(string message){if(web.CoreWebView2==null)return;await web.CoreWebView2.ExecuteScriptAsync("window.kozyNotice?.("+JsonSerializer.Serialize(message)+")");}
    private async Task StartWeb()
    {
        try
        {
            await web.EnsureCoreWebView2Async();
            web.CoreWebView2.Settings.AreDefaultContextMenusEnabled=false;
            web.CoreWebView2.WebMessageReceived+=async (_,e)=>
            {
                string msg;try{msg=e.TryGetWebMessageAsString();}catch{return;}
                if(msg=="drag"){ReleaseCapture();SendMessage(Handle,0xA1,2,0);return;}
                if(msg=="resize"){ReleaseCapture();SendMessage(Handle,0xA1,HTBOTTOMRIGHT,0);return;}
                if(msg=="min"){WindowState=FormWindowState.Minimized;return;}
                if(msg=="max"){WindowState=WindowState==FormWindowState.Maximized?FormWindowState.Normal:FormWindowState.Maximized;return;}
                if(msg=="close"){_ = web.CoreWebView2.ExecuteScriptAsync("window.kozyConfirmClose?.()");return;}
                if(msg=="close-confirmed"){allowClose=true;Close();return;}
                if(msg=="api-status") {await Notify(quorum.Status());return;}
                if(msg=="api-attach") {await Notify(await quorum.Attach());return;}
                if(msg.StartsWith("api-execute:",StringComparison.Ordinal)){await Notify(await quorum.Execute(msg[12..]));return;}
            };
            await web.CoreWebView2.AddScriptToExecuteOnDocumentCreatedAsync(File.ReadAllText(Path.Combine(AppContext.BaseDirectory,"bridge.js")));
            web.NavigationCompleted+=(_,e)=>{if(e.IsSuccess){ready=true;web.Visible=true;splash.Visible=false;_ = Notify(quorum.Status());}else splashLabel.Text="Unable to load KozyExecutor UI. Check your internet connection.";};
            web.Source=new Uri("https://real-script-studio.lovable.app/");
        }
        catch(Exception ex){splashLabel.Text="Startup error: "+ex.Message;}
    }
    private sealed record SizeState(int Width,int Height);
}

// Explicit opt-in local integration. No DLL is loaded until the user presses Attach.
public sealed class QuorumBridge
{
    private object? instance;
    private Type? moduleType;
    private string? error;
    private readonly string folder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),"Downloads","QuorumAPI");
    public string Status()=>!File.Exists(Path.Combine(folder,"QuorumAPI.dll"))?"QuorumAPI not found in Downloads\\QuorumAPI. No attachment attempted.":instance==null?"QuorumAPI files found. Not attached. Click Inject to try connecting.":"QuorumAPI loaded. " + (IsAttached()?"Attached":"Not attached");
    private bool IsAttached(){try{return moduleType?.GetMethod("IsAttached",Type.EmptyTypes)?.Invoke(instance,null) is true;}catch{return false;}}
    private void Initialize()
    {
        if(instance!=null)return;
        string dll=Path.Combine(folder,"QuorumAPI.dll");if(!File.Exists(dll))throw new FileNotFoundException("QuorumAPI.dll not found in Downloads\\QuorumAPI.");
        var asm=Assembly.LoadFrom(dll);moduleType=asm.GetType("QuorumAPI.QuorumModule")??throw new InvalidOperationException("QuorumModule not found in DLL.");
        foreach(var setting in new[]{"UseAutoUpdate","UseAPIAutoUpdate","UseDependencyChecker"})moduleType.GetProperty(setting,BindingFlags.Public|BindingFlags.Static)?.SetValue(null,false);
        instance=Activator.CreateInstance(moduleType)??throw new InvalidOperationException("Could not initialize QuorumAPI.");
        moduleType.GetMethod("SetBase",new[]{typeof(string)})?.Invoke(instance,new object[]{"Xeno"});
    }
    private async Task<string> Invoke(string method,params object[] args)
    {
        var matches=moduleType!.GetMethods().Where(m=>m.Name==method&&m.GetParameters().Length==args.Length).ToList();
        var selected=matches.FirstOrDefault(m=>m.GetParameters().Select(p=>p.ParameterType).SequenceEqual(args.Select(a=>a.GetType())));
        if(selected==null)throw new MissingMethodException("Expected "+method+" method not found.");
        var result=selected.Invoke(instance,args);
        if(result is Task task){await task;return IsAttached()?"Connected to Roblox.":"Request completed. Connection not confirmed.";}
        return result?.ToString()??"Request completed.";
    }
    public async Task<string> Attach(){try{Initialize();error=null;return await Invoke("AttachAPI");}catch(Exception ex){error=ex.GetBaseException().Message;return "Attach failed: "+error;}}
    public async Task<string> Execute(string script)
    {
        if(string.IsNullOrWhiteSpace(script))return "Editor is empty.";
        if(instance==null||!IsAttached())return "Not attached. Click Inject first.";
        try{return await Invoke("ExecuteScript",script);}catch(Exception ex){return "Execute failed: "+ex.GetBaseException().Message;}
    }
}
