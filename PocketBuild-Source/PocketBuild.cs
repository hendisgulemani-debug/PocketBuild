using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Management;
using System.Windows.Forms;
using System.Xml.Serialization;
using System.Xml;

public class BuildEntry {
    public string Version = "";
    public string FilePath = "";
    public override string ToString() { return Version + "  ·  " + Path.GetFileName(FilePath); }
}
public class ProjectEntry {
    public string Name = "";
    public string Notes = "";
    public string TestFlight = "";
    public List<BuildEntry> Builds = new List<BuildEntry>();
    public override string ToString() { return Name; }
}
public class Library {
    public bool Dark;
    public List<ProjectEntry> Projects = new List<ProjectEntry>();
}

public class PocketBuild : Form {
    Library library = new Library();
    string folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "PocketBuild");
    ListBox projects = new ListBox(), builds = new ListBox();
    TextBox name = new TextBox(), notes = new TextBox(), link = new TextBox();
    Label device = new Label(), heading = new Label(), status = new Label();
    Button theme = new Button();
    Panel sidebar = new Panel(), main = new Panel();
    List<Control> surfaces = new List<Control>(), inputs = new List<Control>(), labels = new List<Control>(), buttons = new List<Control>();
    ProjectEntry current;
    bool changing;

    [STAThread] public static void Main() {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.Run(new PocketBuild());
    }
    public PocketBuild() {
        Text = "PocketBuild";
        Font = new Font("Segoe UI", 10);
        Size = new Size(980, 680);
        MinimumSize = new Size(780, 550);
        StartPosition = FormStartPosition.CenterScreen;
        LoadLibrary();
        var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Padding = new Padding(0) };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 235));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        Controls.Add(root);
        sidebar.Dock = DockStyle.Fill; main.Dock = DockStyle.Fill;
        root.Controls.Add(sidebar, 0, 0); root.Controls.Add(main, 1, 0);
        surfaces.Add(this); surfaces.Add(root); surfaces.Add(sidebar); surfaces.Add(main);
        var side = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(16), ColumnCount = 1, RowCount = 7 };
        side.RowStyles.Add(new RowStyle(SizeType.Absolute, 45));
        side.RowStyles.Add(new RowStyle(SizeType.Absolute, 27));
        side.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        for (int i=0;i<4;i++) side.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        sidebar.Controls.Add(side); surfaces.Add(side);
        var brand = LabelText("PocketBuild", 19, true); side.Controls.Add(brand,0,0);
        side.Controls.Add(LabelText("PROJECTS", 9, true),0,1);
        projects.Dock = DockStyle.Fill; projects.IntegralHeight = false; inputs.Add(projects);
        side.Controls.Add(projects,0,2);
        side.Controls.Add(MakeButton("＋  New project", AddProject),0,3);
        side.Controls.Add(MakeButton("Remove project", RemoveProject),0,4);
        theme = MakeButton("Switch theme", delegate { library.Dark = !library.Dark; ApplyTheme(); SaveLibrary(); });
        side.Controls.Add(theme,0,5);
        side.Controls.Add(LabelText("Local library", 9, false),0,6);

        var grid = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(24), ColumnCount = 1, RowCount = 10 };
        int[] heights = { 40, 46, 28, 36, 28, 36, 28, 100, 34 };
        foreach (int h in heights) grid.RowStyles.Add(new RowStyle(SizeType.Absolute,h));
        grid.RowStyles.Add(new RowStyle(SizeType.Percent,100));
        main.Controls.Add(grid); surfaces.Add(grid);
        heading = LabelText("Project workspace", 18, true); grid.Controls.Add(heading,0,0);
        var deviceRow = new TableLayoutPanel { Dock=DockStyle.Fill, ColumnCount=2, RowCount=1 };
        deviceRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
        deviceRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,110));
        surfaces.Add(deviceRow);
        device.Dock=DockStyle.Fill; device.TextAlign=ContentAlignment.MiddleLeft; labels.Add(device);
        deviceRow.Controls.Add(device,0,0);
        deviceRow.Controls.Add(MakeButton("Refresh", RefreshDevices),1,0);
        grid.Controls.Add(deviceRow,0,1);
        grid.Controls.Add(LabelText("Project name", 10, true),0,2);
        ConfigureText(name); grid.Controls.Add(name,0,3);
        grid.Controls.Add(LabelText("TestFlight invite URL", 10, true),0,4);
        var linkRow = new TableLayoutPanel { Dock=DockStyle.Fill, ColumnCount=2, RowCount=1 };
        linkRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
        linkRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,85)); surfaces.Add(linkRow);
        ConfigureText(link); linkRow.Controls.Add(link,0,0);
        linkRow.Controls.Add(MakeButton("Open", OpenLink),1,0); grid.Controls.Add(linkRow,0,5);
        grid.Controls.Add(LabelText("Project notes", 10, true),0,6);
        ConfigureText(notes); notes.Multiline=true; notes.ScrollBars=ScrollBars.Vertical; grid.Controls.Add(notes,0,7);
        var actions = new FlowLayoutPanel { Dock=DockStyle.Fill, WrapContents=false };
        surfaces.Add(actions);
        actions.Controls.Add(MakeButton("Save project", SaveCurrent));
        status.AutoSize=true; status.Margin=new Padding(8,8,0,0); labels.Add(status); actions.Controls.Add(status);
        grid.Controls.Add(actions,0,8);
        var libraryPanel = new TableLayoutPanel { Dock=DockStyle.Fill, ColumnCount=1, RowCount=3 };
        libraryPanel.RowStyles.Add(new RowStyle(SizeType.Absolute,28));
        libraryPanel.RowStyles.Add(new RowStyle(SizeType.Percent,100));
        libraryPanel.RowStyles.Add(new RowStyle(SizeType.Absolute,36)); surfaces.Add(libraryPanel);
        libraryPanel.Controls.Add(LabelText("Build history", 10, true),0,0);
        builds.Dock=DockStyle.Fill; builds.IntegralHeight=false; inputs.Add(builds); libraryPanel.Controls.Add(builds,0,1);
        var buildActions = new FlowLayoutPanel { Dock=DockStyle.Fill, WrapContents=false }; surfaces.Add(buildActions);
        buildActions.Controls.Add(MakeButton("Add build file", AddBuild));
        buildActions.Controls.Add(MakeButton("Show in folder", ShowBuild));
        buildActions.Controls.Add(MakeButton("Remove", RemoveBuild));
        libraryPanel.Controls.Add(buildActions,0,2);
        grid.Controls.Add(libraryPanel,0,9);
        projects.SelectedIndexChanged += delegate { SelectProject(); };
        ApplyTheme(); RefreshProjects(null); RefreshDevices();
        FormClosing += delegate(object sender, FormClosingEventArgs e) {
            if(current==null || (name.Text==current.Name && notes.Text==current.Notes && link.Text==current.TestFlight)) return;
            var answer=MessageBox.Show(this,"Save changes before closing?","Unsaved changes",MessageBoxButtons.YesNoCancel);
            if(answer==DialogResult.Cancel) { e.Cancel=true; return; }
            if(answer==DialogResult.Yes) {
                if(!CommitFields()) { e.Cancel=true; return; }
                SaveLibrary();
            }
        };
    }
    Label LabelText(string text, float size, bool bold) {
        var l = new Label { Text=text, Dock=DockStyle.Fill, TextAlign=ContentAlignment.MiddleLeft,
            Font=new Font("Segoe UI",size,bold?FontStyle.Bold:FontStyle.Regular) };
        labels.Add(l); return l;
    }
    Button MakeButton(string text, Action action) {
        var b=new Button { Text=text, FlatStyle=FlatStyle.Flat, Dock=DockStyle.Fill, Margin=new Padding(2) };
        b.Width=Math.Max(94,TextRenderer.MeasureText(text,Font).Width+24); b.Height=30; b.Click += delegate { action(); }; buttons.Add(b); return b;
    }
    void ConfigureText(TextBox t) { t.Dock=DockStyle.Fill; t.BorderStyle=BorderStyle.FixedSingle; inputs.Add(t); }
    void ApplyTheme() {
        Color bg=library.Dark?Color.FromArgb(31,34,42):Color.FromArgb(246,248,252);
        Color panel=library.Dark?Color.FromArgb(41,45,55):Color.White;
        Color fg=library.Dark?Color.FromArgb(232,236,244):Color.FromArgb(34,43,60);
        Color accent=library.Dark?Color.FromArgb(63,75,100):Color.FromArgb(222,232,252);
        foreach(Control c in surfaces) { c.BackColor=bg; c.ForeColor=fg; }
        sidebar.BackColor=panel;
        foreach(Control c in labels) { c.ForeColor=fg; }
        foreach(Control c in inputs) { c.BackColor=panel; c.ForeColor=fg; }
        foreach(Control c in buttons) { if(c.Parent is FlowLayoutPanel) c.Dock=DockStyle.None; c.BackColor=accent; c.ForeColor=fg; ((Button)c).FlatAppearance.BorderSize=0; }
        theme.Text=library.Dark?"Light theme":"Dark theme";
    }
    void LoadLibrary() {
        try {
            string file=Path.Combine(folder,"library.xml");
            if(File.Exists(file)) using(var s=File.OpenRead(file)) library=(Library)new XmlSerializer(typeof(Library)).Deserialize(s);
        } catch(Exception e) { MessageBox.Show("Could not read the library: "+e.Message); }
    }
    void SaveLibrary() {
        try {
            Directory.CreateDirectory(folder);
            string file=Path.Combine(folder,"library.xml"), temp=Path.Combine(folder,"library.tmp");
            using(var s=File.Create(temp))
            using(var writer=XmlWriter.Create(s,new XmlWriterSettings { Indent=true, NewLineHandling=NewLineHandling.Entitize }))
                new XmlSerializer(typeof(Library)).Serialize(writer,library);
            if(File.Exists(file)) File.Replace(temp,file,null); else File.Move(temp,file);
        } catch(Exception e) { MessageBox.Show("Could not save the library: "+e.Message); }
    }
    void RefreshProjects(ProjectEntry select) {
        changing=true; projects.Items.Clear();
        foreach(var p in library.Projects) projects.Items.Add(p);
        projects.SelectedItem=select;
        if(projects.SelectedIndex<0 && projects.Items.Count>0) projects.SelectedIndex=0;
        changing=false; SelectProject();
    }
    void SelectProject() {
        if(changing) return;
        var next=projects.SelectedItem as ProjectEntry;
        if(current!=null && next!=current && library.Projects.Contains(current) &&
           (name.Text!=current.Name || notes.Text!=current.Notes || link.Text!=current.TestFlight)) {
            var answer=MessageBox.Show(this,"Save changes to the current project?","Unsaved changes",MessageBoxButtons.YesNoCancel);
            if(answer==DialogResult.Cancel || (answer==DialogResult.Yes && !CommitFields())) {
                changing=true; projects.SelectedItem=current; changing=false; return;
            }
            if(answer==DialogResult.Yes) SaveLibrary();
        }
        current=next;
        name.Text=current==null?"":current.Name;
        notes.Text=current==null?"":current.Notes;
        link.Text=current==null?"":current.TestFlight;
        heading.Text=current==null?"Project workspace":current.Name;
        name.Enabled=notes.Enabled=link.Enabled=current!=null;
        RefreshBuilds(); status.Text="";
    }
    void RefreshBuilds() {
        builds.Items.Clear();
        if(current!=null) foreach(var b in current.Builds) builds.Items.Add(b);
    }
    string Ask(string title,string initial) {
        using(var d=new Form { Text=title, Size=new Size(380,150), StartPosition=FormStartPosition.CenterParent, FormBorderStyle=FormBorderStyle.FixedDialog, MinimizeBox=false, MaximizeBox=false }) {
            var t=new TextBox { Text=initial, Left=14,Top=14,Width=335 };
            var ok=new Button { Text="OK", DialogResult=DialogResult.OK, Left=180,Top=49,Width=80 };
            var cancel=new Button { Text="Cancel", DialogResult=DialogResult.Cancel, Left=269,Top=49,Width=80 };
            d.Controls.Add(t); d.Controls.Add(ok); d.Controls.Add(cancel); d.AcceptButton=ok; d.CancelButton=cancel;
            return d.ShowDialog(this)==DialogResult.OK?t.Text.Trim():null;
        }
    }
    void AddProject() {
        string n=Ask("New project",""); if(String.IsNullOrWhiteSpace(n)) return;
        var p=new ProjectEntry { Name=n }; library.Projects.Add(p); SaveLibrary(); RefreshProjects(p);
    }
    void RemoveProject() {
        if(current==null) return;
        if(MessageBox.Show(this,"Remove this project from the library? Files on disk will remain.","Remove project",MessageBoxButtons.YesNo)!=DialogResult.Yes) return;
        library.Projects.Remove(current); SaveLibrary(); RefreshProjects(null);
    }
    void SaveCurrent() {
        if(current==null || !CommitFields()) return;
        var p=current; SaveLibrary(); RefreshProjects(p); status.Text="Saved";
    }
    bool CommitFields() {
        if(String.IsNullOrWhiteSpace(name.Text)) { MessageBox.Show(this,"Enter a project name."); return false; }
        if(!String.IsNullOrWhiteSpace(link.Text) && !ValidLink(link.Text.Trim())) { MessageBox.Show(this,"Use an https://testflight.apple.com/ invite link."); return false; }
        current.Name=name.Text.Trim(); current.Notes=notes.Text; current.TestFlight=link.Text.Trim(); return true;
    }
    bool ValidLink(string text) {
        Uri u; return Uri.TryCreate(text,UriKind.Absolute,out u) && u.Scheme=="https" && u.Host.Equals("testflight.apple.com",StringComparison.OrdinalIgnoreCase) && String.IsNullOrEmpty(u.UserInfo);
    }
    void OpenLink() {
        string text=link.Text.Trim();
        if(!ValidLink(text)) { MessageBox.Show(this,"Enter a valid TestFlight invite URL first."); return; }
        try { Process.Start(text); } catch(Exception e) { MessageBox.Show(this,e.Message); }
    }
    void AddBuild() {
        if(current==null) { MessageBox.Show(this,"Create a project first."); return; }
        using(var d=new OpenFileDialog { Title="Choose a build file", Filter="Build files (*.ipa;*.zip)|*.ipa;*.zip|All files (*.*)|*.*" }) {
            if(d.ShowDialog(this)!=DialogResult.OK) return;
            foreach(var b in current.Builds) if(String.Equals(b.FilePath,d.FileName,StringComparison.OrdinalIgnoreCase)) { MessageBox.Show(this,"This file is already in the build history."); return; }
            string version=Ask("Build version",""); if(String.IsNullOrWhiteSpace(version)) return;
            current.Builds.Add(new BuildEntry { Version=version, FilePath=d.FileName });
            SaveLibrary(); RefreshBuilds();
        }
    }
    void ShowBuild() {
        var b=builds.SelectedItem as BuildEntry; if(b==null) return;
        if(!File.Exists(b.FilePath)) { MessageBox.Show(this,"The file is no longer at its saved location."); return; }
        try { Process.Start("explorer.exe","/select,\""+b.FilePath+"\""); } catch(Exception e) { MessageBox.Show(this,e.Message); }
    }
    void RemoveBuild() {
        var b=builds.SelectedItem as BuildEntry; if(b==null || current==null) return;
        current.Builds.Remove(b); SaveLibrary(); RefreshBuilds();
    }
    void RefreshDevices() {
        try {
            var found=new List<string>();
            using(var search=new ManagementObjectSearcher("SELECT Name FROM Win32_PnPEntity WHERE ConfigManagerErrorCode = 0"))
            using(var results=search.Get()) {
                foreach(ManagementObject item in results) {
                    string n=Convert.ToString(item["Name"]);
                    if(n.IndexOf("iPhone",StringComparison.OrdinalIgnoreCase)>=0 && !found.Contains(n)) found.Add(n);
                    item.Dispose();
                }
            }
            device.Text=found.Count==0?"No iPhone detected":"Detected: "+String.Join(", ",found.ToArray());
        } catch { device.Text="Device list unavailable"; }
        device.AutoEllipsis=true;
    }
}
