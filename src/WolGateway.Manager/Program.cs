using System.Windows;
using System.Windows.Controls;
using System.IO;
using System.Text.Json;
using System.Net;
using System.Diagnostics;
using WolGateway.Core;
using Microsoft.Win32;
class Program
{
    static readonly string PathName = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "WolGateway", "config.json");
    static readonly JsonSerializerOptions Options = new() { WriteIndented = true };
    [STAThread] static void Main()
    {
        var app = new Application();
        var panel = new StackPanel { Margin = new Thickness(20) };
        var grid = new DataGrid { AutoGenerateColumns = true, Height = 280, CanUserAddRows = true, CanUserDeleteRows = true };
        var sources = new TextBox { Text = "192.168.1.0/24" };
        var port = new TextBox { Text = "9" };
        var rows = new System.Collections.ObjectModel.ObservableCollection<Row>();
        grid.ItemsSource = rows;
        panel.Children.Add(new TextBlock { Text = "WOL Gateway", FontSize = 26 });
        panel.Children.Add(new TextBlock { Text = "Allowed source CIDRs (comma separated)" }); panel.Children.Add(sources);
        panel.Children.Add(new TextBlock { Text = "UDP listen port" }); panel.Children.Add(port);
        panel.Children.Add(new TextBlock { Text = "Targets — enter incoming MAC, destination MAC, local IPv4 and destination broadcast IPv4" });
        panel.Children.Add(grid);
        Configuration Read()
        {
            grid.CommitEdit(DataGridEditingUnit.Cell, true); grid.CommitEdit(DataGridEditingUnit.Row, true);
            var networks = sources.Text.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
            if (networks.Length == 0 || networks.Any(n => !IPNetwork.TryParse(n, out var net) || net.BaseAddress.AddressFamily != System.Net.Sockets.AddressFamily.InterNetwork || net.PrefixLength == 0)) throw new ArgumentException("Enter restricted IPv4 CIDRs");
            int p = int.Parse(port.Text); if (p < 1 || p > 65535) throw new ArgumentException("Invalid port");
            var targets = rows.Select(r => new Target(r.Name,r.IncomingMac,r.DestinationMac,r.LocalAddress,r.BroadcastAddress,r.Port)).ToArray();
            foreach (var t in targets) { Relay.Magic(t.IncomingMac); Relay.Magic(t.DestinationMac); foreach(var ip in new[]{t.LocalAddress,t.BroadcastAddress}) if(IPAddress.Parse(ip).AddressFamily != System.Net.Sockets.AddressFamily.InterNetwork) throw new ArgumentException("IPv4 required"); if(t.Port < 1 || t.Port > 65535) throw new ArgumentException("Invalid target port"); }
            return new Configuration(networks, targets, p);
        }
        void Load(string path)
        {
            var c = JsonSerializer.Deserialize<Configuration>(File.ReadAllText(path)) ?? throw new InvalidDataException();
            sources.Text = string.Join(", ", c.AllowedSources); port.Text = c.ListenPort.ToString(); rows.Clear();
            foreach (var t in c.Targets) rows.Add(new Row { Name=t.Name, IncomingMac=t.IncomingMac, DestinationMac=t.DestinationMac, LocalAddress=t.LocalAddress, BroadcastAddress=t.BroadcastAddress, Port=t.Port });
        }
        void Button(string label, Action action)
        {
            var b = new Button { Content = label, Margin = new Thickness(0,5,0,0) };
            b.Click += (_,_) => { try { action(); } catch(Exception e) { MessageBox.Show(e.Message); } }; panel.Children.Add(b);
        }
        Button("Import JSON", () => { var d=new OpenFileDialog{Filter="JSON|*.json"}; if(d.ShowDialog()==true) Load(d.FileName); });
        Button("Export JSON", () => { var d=new SaveFileDialog{Filter="JSON|*.json"}; if(d.ShowDialog()==true) File.WriteAllText(d.FileName,JsonSerializer.Serialize(Read(),Options)); });
        Button("Save configuration", () => { if(!Directory.Exists(Path.GetDirectoryName(PathName))) throw new InvalidOperationException("Install protected configuration directory first"); File.WriteAllText(PathName,JsonSerializer.Serialize(Read(),Options)); MessageBox.Show("Saved. Restart service to apply. Update firewall if source networks or port changed."); });
        Button("Open Windows services", () => Process.Start(new ProcessStartInfo("services.msc"){UseShellExecute=true}));
        if(File.Exists(PathName)) try { Load(PathName); } catch(Exception e) { MessageBox.Show(e.Message); }
        app.Run(new Window { Title="WOL Gateway (preview)", Width=1100, Height=650, Content=new ScrollViewer{Content=panel} });
    }
    public class Row { public string Name{get;set;}=""; public string IncomingMac{get;set;}=""; public string DestinationMac{get;set;}=""; public string LocalAddress{get;set;}=""; public string BroadcastAddress{get;set;}=""; public int Port{get;set;}=9; }
}
