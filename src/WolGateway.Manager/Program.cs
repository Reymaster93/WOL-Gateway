using System.Windows;
using System.Windows.Controls;
using System.IO;
using System.Text.Json;
using System.Net;
using System.Diagnostics;
using WolGateway.Core;
using Microsoft.Win32;
public class Program
{
    static readonly string Root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "WolGateway");
    static readonly string PathName = Path.Combine(Root, "config.json");
    static readonly JsonSerializerOptions Options = new() { WriteIndented = true };
    static async Task<string> Manage(string action)
    {
        var script = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "Manage-Service.ps1"));
        var psi = new ProcessStartInfo(Path.Combine(Environment.SystemDirectory,"WindowsPowerShell","v1.0","powershell.exe")) { UseShellExecute=false, CreateNoWindow=true, RedirectStandardOutput=true, RedirectStandardError=true };
        foreach(var arg in new[]{"-NoProfile","-NonInteractive","-ExecutionPolicy","Bypass","-File",script,"-Action",action}) psi.ArgumentList.Add(arg);
        using var process = Process.Start(psi) ?? throw new InvalidOperationException("Cannot launch service manager");
        var stdout = process.StandardOutput.ReadToEndAsync(); var stderr = process.StandardError.ReadToEndAsync();
        await process.WaitForExitAsync();
        var output = await stdout + Environment.NewLine + await stderr;
        if(process.ExitCode != 0) throw new InvalidOperationException(output);
        return output;
    }
    [STAThread] static void Main()
    {
        var app = new Application();
        var panel = new StackPanel { Margin = new Thickness(20) };
        var grid = new DataGrid { AutoGenerateColumns = true, Height = 230, CanUserAddRows = true, CanUserDeleteRows = true };
        var sources = new TextBox { Text = "" };
        var port = new TextBox { Text = "9" };
        var status = new TextBlock { TextWrapping=TextWrapping.Wrap, Margin=new Thickness(0,8,0,8) };
        var rows = new System.Collections.ObjectModel.ObservableCollection<Row>();
        grid.ItemsSource = rows;
        panel.Children.Add(new TextBlock { Text = "WOL Gateway", FontSize = 26 });
        panel.Children.Add(new TextBlock { Text = "Allowed IPv4 source CIDRs (comma separated). VPN: use the sending device's /32 address." }); panel.Children.Add(sources);
        panel.Children.Add(new TextBlock { Text = "UDP listen port" }); panel.Children.Add(port);
        panel.Children.Add(new TextBlock { Text = "Targets — one row per incoming MAC. Repeat the destination for additional incoming MACs." });
        panel.Children.Add(grid);
        var adapters = new ComboBox { ItemsSource=Relay.Interfaces().Where(a=>a.Prefix is >=1 and <=30).Select(a=>new Adapter(a.Name,a.Address,a.Prefix)).ToList(), DisplayMemberPath="Label" };
        var targetIp = new TextBox();
        panel.Children.Add(new TextBlock { Text="Select target row, choose outgoing adapter, enter target IPv4 (optional), then calculate broadcast." });
        panel.Children.Add(adapters); panel.Children.Add(targetIp);
        Configuration Read()
        {
            grid.CommitEdit(DataGridEditingUnit.Cell,true); grid.CommitEdit(DataGridEditingUnit.Row,true);
            var networks=sources.Text.Split(',',StringSplitOptions.TrimEntries|StringSplitOptions.RemoveEmptyEntries);
            var config=new Configuration(networks,rows.Select(r=>new Target(r.Name,r.IncomingMac,r.DestinationMac,r.LocalAddress,r.BroadcastAddress,r.Port,r.TargetIp)).ToArray(),int.Parse(port.Text));
            Relay.Validate(config); return config;
        }
        void Load(string path)
        {
            var c=JsonSerializer.Deserialize<Configuration>(File.ReadAllText(path)) ?? throw new InvalidDataException("Invalid JSON");
            if(c.AllowedSources is null || c.Targets is null) throw new InvalidDataException("Missing arrays");
            sources.Text=string.Join(", ",c.AllowedSources); port.Text=c.ListenPort.ToString(); rows.Clear();
            foreach(var t in c.Targets) rows.Add(new Row{Name=t.Name,IncomingMac=t.IncomingMac,DestinationMac=t.DestinationMac,LocalAddress=t.LocalAddress,BroadcastAddress=t.BroadcastAddress,Port=t.Port,TargetIp=t.TargetIp??""});
        }
        void Button(string label, Func<Task> action)
        {
            var b=new Button{Content=label,Margin=new Thickness(0,4,0,0)};
            b.Click += async (_,_) => { panel.IsEnabled=false; try{await action();}catch(Exception e){MessageBox.Show(e.Message,"WOL Gateway");}finally{panel.IsEnabled=true;} };
            panel.Children.Add(b);
        }
        Task Done()=>Task.CompletedTask;
        Button("Refresh network adapters",()=>{adapters.ItemsSource=Relay.Interfaces().Where(a=>a.Prefix is >=1 and <=30).Select(a=>new Adapter(a.Name,a.Address,a.Prefix)).ToList();return Done();});
        Button("Calculate broadcast for selected row",()=>{grid.CommitEdit(DataGridEditingUnit.Cell,true);grid.CommitEdit(DataGridEditingUnit.Row,true);if(grid.SelectedItem is not Row row || adapters.SelectedItem is not Adapter a) throw new ArgumentException("Select a target row and adapter"); if(!string.IsNullOrWhiteSpace(targetIp.Text)){var ip=Relay.IPv4(targetIp.Text.Trim()); if(!Relay.Broadcast(ip,a.Prefix).Equals(Relay.Broadcast(a.Address,a.Prefix))) throw new ArgumentException("Target IP is not on selected subnet");} if(!string.IsNullOrWhiteSpace(targetIp.Text)) row.TargetIp=targetIp.Text.Trim(); row.LocalAddress=a.Address.ToString();row.BroadcastAddress=Relay.Broadcast(a.Address,a.Prefix).ToString();grid.Items.Refresh();return Done();});
        Button("Import JSON",()=>{var d=new OpenFileDialog{Filter="JSON|*.json"};if(d.ShowDialog()==true)Load(d.FileName);return Done();});
        Button("Export JSON",()=>{var c=Read();var d=new SaveFileDialog{Filter="JSON|*.json",FileName="wol-backup.json"};if(d.ShowDialog()==true)File.WriteAllText(d.FileName,JsonSerializer.Serialize(c,Options));return Done();});
        Button("Save and activate service",async()=>{var c=Read();if(c.Targets.Length==0)throw new ArgumentException("Add at least one target");if(!Directory.Exists(Root))throw new InvalidOperationException("Install WOL Gateway first"); var tmp=PathName+".tmp";File.WriteAllText(tmp,JsonSerializer.Serialize(c,Options));File.Move(tmp,PathName,true);await Manage("Apply");status.Text="Service activation requested. Check service status and diagnostics.";});
        Button("Stop service and disable auto-start",async()=>{await Manage("Stop");status.Text="Service stopped.";});
        Button("Send test wake to selected target",async()=>{var row=grid.SelectedItem as Row ?? throw new ArgumentException("Select a target");var c=Read();var index=rows.IndexOf(row);await Relay.Wake(c.Targets[index]);status.Text="Packet sent. Verify the target physically wakes.";});
        Button("Service status",async()=>{status.Text=await Manage("Status");});
        Button("View relay log",()=>{var log=Path.Combine(Root,"logs","relay.log");if(!File.Exists(log))throw new InvalidOperationException("No log yet");Process.Start(new ProcessStartInfo("notepad.exe"){UseShellExecute=true,Arguments="\""+log+"\""});return Done();});
        panel.Children.Add(status);
        if(File.Exists(PathName))try{Load(PathName);}catch(Exception e){MessageBox.Show(e.Message);}
        app.Run(new Window{Title="WOL Gateway 0.1 alpha",Width=1100,Height=820,Content=new ScrollViewer{Content=panel}});
    }
    public record Adapter(string Name,IPAddress Address,int Prefix){public string Label=>$"{Name} — {Address}/{Prefix}";}
    public class Row {public string Name{get;set;}="";public string IncomingMac{get;set;}="";public string DestinationMac{get;set;}="";public string LocalAddress{get;set;}="";public string BroadcastAddress{get;set;}="";public int Port{get;set;}=9;public string TargetIp{get;set;}="";}
}
