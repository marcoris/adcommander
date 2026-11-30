using System;
using System.Collections.Generic;
using System.Windows.Forms;
using AD_Commander.Generators;
using AD_Commander.Models;

namespace AD_Commander.UI;

// The "Pre-AD" tab (External strand): shows example attacker-box commands for the steps BEFORE you
// have an AD foothold. Guidance/examples only - these are bash commands you run on Kali, not AD
// commands. Once you have a username list or a credential, the rest of the tool takes over.
public sealed class ExternalTab : UserControl, ICommandTab
{
    public AttackStrang Strang => AttackStrang.External;
    public AttackPhase Phase => AttackPhase.External;

    private static readonly string[] Steps =
    {
        "Recon / port scan",
        "SMB enum (no creds)",
        "SSH SOCKS pivot",
        "Scan via proxychains",
        "Username enum (kerbrute)",
        "LLMNR/NBT poisoning (Responder)",
        "NTLM relay (ntlmrelayx)",
    };

    // Step -> which field keys are shown for it.
    private static readonly Dictionary<string, string[]> StepFields = new()
    {
        ["Recon / port scan"]              = new[] { "Target" },
        ["SMB enum (no creds)"]            = new[] { "Target" },
        ["SSH SOCKS pivot"]                = new[] { "Key", "User", "Host" },
        ["Scan via proxychains"]           = new[] { "Range" },
        ["Username enum (kerbrute)"]       = new[] { "Domain", "DC", "UserList" },
        ["LLMNR/NBT poisoning (Responder)"]= new[] { "Interface" },
        ["NTLM relay (ntlmrelayx)"]        = new[] { "Targets" },
    };

    private readonly ComboBox _stepBox = new ComboBox();

    private readonly TextBox _targetBox = new TextBox();
    private readonly TextBox _keyBox = new TextBox();
    private readonly TextBox _userBox = new TextBox();
    private readonly TextBox _hostBox = new TextBox();
    private readonly TextBox _rangeBox = new TextBox();
    private readonly TextBox _domainBox = new TextBox();
    private readonly TextBox _dcBox = new TextBox();
    private readonly TextBox _userListBox = new TextBox();
    private readonly TextBox _interfaceBox = new TextBox();
    private readonly TextBox _targetsBox = new TextBox();

    private readonly Dictionary<string, Control> _rows = new();

    public ExternalTab()
    {
        BuildUi();
    }

    private void BuildUi()
    {
        Dock = DockStyle.Fill;

        FlowLayoutPanel root = new FlowLayoutPanel();
        root.Dock = DockStyle.Fill;
        root.FlowDirection = FlowDirection.TopDown;
        root.WrapContents = false;
        root.AutoScroll = true;
        root.Padding = new Padding(10);

        Label note = new Label();
        note.Text = "Pre-AD: example commands for your Kali box (not run here).";
        note.AutoSize = true;
        note.Margin = new Padding(3, 3, 3, 8);
        root.Controls.Add(note);

        _stepBox.DropDownStyle = ComboBoxStyle.DropDownList;
        foreach (string s in Steps)
        {
            _stepBox.Items.Add(s);
        }
        _stepBox.SelectedIndexChanged += OnStepChanged;
        root.Controls.Add(MakeRow("Step:", _stepBox));

        root.Controls.Add(TrackedRow("Target", "Target (IP/host):", _targetBox));
        root.Controls.Add(TrackedRow("Key", "SSH key:", _keyBox));
        root.Controls.Add(TrackedRow("User", "SSH user:", _userBox));
        root.Controls.Add(TrackedRow("Host", "Foothold host:", _hostBox));
        root.Controls.Add(TrackedRow("Range", "Internal range:", _rangeBox));
        root.Controls.Add(TrackedRow("Domain", "Domain:", _domainBox));
        root.Controls.Add(TrackedRow("DC", "DC (IP):", _dcBox));
        root.Controls.Add(TrackedRow("UserList", "User list file:", _userListBox));
        root.Controls.Add(TrackedRow("Interface", "Interface:", _interfaceBox));
        root.Controls.Add(TrackedRow("Targets", "Targets file:", _targetsBox));

        ToolTip tips = new ToolTip();
        tips.SetToolTip(_stepBox, "The pre-AD step to show an example command for.");
        tips.SetToolTip(_targetBox, "Target IP or hostname.");
        tips.SetToolTip(_keyBox, "Path to your SSH private key.");
        tips.SetToolTip(_userBox, "SSH username on the foothold host.");
        tips.SetToolTip(_hostBox, "The foothold host you tunnel through.");
        tips.SetToolTip(_rangeBox, "Internal subnet, e.g. 10.10.1.0/24.");
        tips.SetToolTip(_domainBox, "AD domain FQDN, e.g. inlanefreight.local.");
        tips.SetToolTip(_dcBox, "Domain controller IP.");
        tips.SetToolTip(_userListBox, "File with candidate usernames.");
        tips.SetToolTip(_interfaceBox, "Network interface, e.g. tun0.");
        tips.SetToolTip(_targetsBox, "File with relay targets.");

        Controls.Add(root);

        _stepBox.SelectedIndex = 0;
    }

    private Control TrackedRow(string key, string caption, Control field)
    {
        TableLayoutPanel row = MakeRow(caption, field);
        _rows[key] = row;
        return row;
    }

    private TableLayoutPanel MakeRow(string caption, Control field)
    {
        TableLayoutPanel row = new TableLayoutPanel();
        row.ColumnCount = 2;
        row.AutoSize = true;
        row.Margin = new Padding(0);
        row.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 130f));
        row.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 330f));

        Label cap = new Label();
        cap.Text = caption;
        cap.AutoSize = true;
        cap.Anchor = AnchorStyles.Left;
        cap.Margin = new Padding(3, 7, 3, 3);

        if (field is TextBox || field is ComboBox)
        {
            field.Width = 310;
        }
        field.Anchor = AnchorStyles.Left;
        field.Margin = new Padding(3, 4, 3, 3);

        row.Controls.Add(cap, 0, 0);
        row.Controls.Add(field, 1, 0);
        return row;
    }

    private void OnStepChanged(object? sender, EventArgs e)
    {
        string step = _stepBox.SelectedItem?.ToString() ?? "";
        string[] show = StepFields.TryGetValue(step, out var f) ? f : Array.Empty<string>();

        foreach (KeyValuePair<string, Control> kv in _rows)
        {
            kv.Value.Visible = Array.IndexOf(show, kv.Key) >= 0;
        }
    }

    public CommandResult Generate(CredentialInput credential)
    {
        // credential is unused: pre-AD steps run before you have any AD credential.
        string step = _stepBox.SelectedItem?.ToString() ?? "";
        if (step.Length == 0)
        {
            return CommandResult.Fail("Please select a pre-AD step.");
        }

        string Val(string key, TextBox box)
            => (_rows.TryGetValue(key, out var r) && r.Visible) ? box.Text.Trim() : "";

        string script = ExternalGenerator.Generate(
            step,
            Val("Target", _targetBox),
            Val("Key", _keyBox),
            Val("User", _userBox),
            Val("Host", _hostBox),
            Val("Range", _rangeBox),
            Val("Domain", _domainBox),
            Val("DC", _dcBox),
            Val("UserList", _userListBox),
            Val("Interface", _interfaceBox),
            Val("Targets", _targetsBox));

        return CommandResult.Ok(script);
    }
}
