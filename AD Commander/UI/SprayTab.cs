using System;
using System.Collections.Generic;
using System.Windows.Forms;
using AD_Commander.Generators;
using AD_Commander.Models;

namespace AD_Commander.UI;

// The "Spray/Enum" tab (No-credentials strand): username enumeration and password spraying to get a
// first credential, with no login required. Self-contained: kerbrute/DomainPasswordSpray take their
// own target/user list. Text generation only; nothing is executed.
public sealed class SprayTab : UserControl, ICommandTab
{
    public AttackStrang Strang => AttackStrang.NoCredentials;
    public AttackPhase Phase => AttackPhase.NoCredEnumeration;

    private const string KerbruteUrl = "http://10.10.14.5:8000/kerbrute.exe";
    private const string DpsUrl = "https://raw.githubusercontent.com/dafthack/DomainPasswordSpray/master/DomainPasswordSpray.ps1";

    private static readonly string[] Actions =
    {
        "kerbrute userenum",
        "kerbrute passwordspray",
        "DomainPasswordSpray",
    };

    private static readonly Dictionary<string, string[]> ActionFields = new()
    {
        ["kerbrute userenum"]      = new[] { "UserList", "Domain", "DC", "OutFile" },
        ["kerbrute passwordspray"] = new[] { "UserList", "Password", "Domain", "DC", "OutFile", "Delay", "UserAsPass", "Safe" },
        ["DomainPasswordSpray"]    = new[] { "UserList", "Password", "PasswordList", "Domain", "OutFile", "Filter", "Delay", "Jitter", "UserAsPass", "Force" },
    };

    private readonly ComboBox _actionBox = new ComboBox();

    private readonly TextBox _userListBox = new TextBox();
    private readonly TextBox _passwordBox = new TextBox();
    private readonly TextBox _passwordListBox = new TextBox();
    private readonly TextBox _domainBox = new TextBox();
    private readonly TextBox _dcBox = new TextBox();
    private readonly TextBox _outFileBox = new TextBox();
    private readonly TextBox _filterBox = new TextBox();
    private readonly TextBox _delayBox = new TextBox();
    private readonly TextBox _jitterBox = new TextBox();
    private readonly CheckBox _userAsPassBox = new CheckBox();
    private readonly CheckBox _safeBox = new CheckBox();
    private readonly CheckBox _forceBox = new CheckBox();
    private readonly CheckBox _downloadBox = new CheckBox();
    private readonly TextBox _urlBox = new TextBox();

    private readonly Dictionary<string, Control> _rows = new();

    public SprayTab()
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

        _actionBox.DropDownStyle = ComboBoxStyle.DropDownList;
        foreach (string a in Actions)
        {
            _actionBox.Items.Add(a);
        }
        _actionBox.SelectedIndexChanged += OnActionChanged;
        root.Controls.Add(MakeRow("Action:", _actionBox));

        root.Controls.Add(TrackedRow("UserList", "User list file:", _userListBox));
        root.Controls.Add(TrackedRow("Password", "Password:", _passwordBox));
        root.Controls.Add(TrackedRow("PasswordList", "Password list file:", _passwordListBox));
        root.Controls.Add(TrackedRow("Domain", "Domain:", _domainBox));
        root.Controls.Add(TrackedRow("DC", "DC:", _dcBox));
        root.Controls.Add(TrackedRow("OutFile", "Output file:", _outFileBox));
        root.Controls.Add(TrackedRow("Filter", "LDAP filter:", _filterBox));
        root.Controls.Add(TrackedRow("Delay", "Delay:", _delayBox));
        root.Controls.Add(TrackedRow("Jitter", "Jitter:", _jitterBox));

        _userAsPassBox.Text = "Username as password";
        _userAsPassBox.AutoSize = true;
        root.Controls.Add(TrackedRow("UserAsPass", "", _userAsPassBox));

        _safeBox.Text = "Safe (abort on first lockout)";
        _safeBox.AutoSize = true;
        root.Controls.Add(TrackedRow("Safe", "", _safeBox));

        _forceBox.Text = "Force (no confirmation prompt)";
        _forceBox.AutoSize = true;
        root.Controls.Add(TrackedRow("Force", "", _forceBox));

        // Delivery (always visible): download the tool first.
        _downloadBox.Text = "Download tool first";
        _downloadBox.AutoSize = true;
        root.Controls.Add(MakeRow("", _downloadBox));
        root.Controls.Add(MakeRow("Download URL:", _urlBox));

        ToolTip tips = new ToolTip();
        tips.SetToolTip(_actionBox, "Username enumeration or password spraying, kerbrute (.exe) or DomainPasswordSpray (.ps1).");
        tips.SetToolTip(_userListBox, "File with candidate usernames.");
        tips.SetToolTip(_passwordBox, "The single password to spray against every user.");
        tips.SetToolTip(_passwordListBox, "File with passwords (DomainPasswordSpray).");
        tips.SetToolTip(_domainBox, "AD domain FQDN, e.g. inlanefreight.local.");
        tips.SetToolTip(_dcBox, "Domain controller (IP/host) for kerbrute.");
        tips.SetToolTip(_outFileBox, "Write results/log to this file.");
        tips.SetToolTip(_filterBox, "DomainPasswordSpray: LDAP filter to pick target users.");
        tips.SetToolTip(_delayBox, "Throttle between attempts. kerbrute: milliseconds. DomainPasswordSpray: seconds.");
        tips.SetToolTip(_jitterBox, "DomainPasswordSpray: random jitter (percent) added to the delay.");
        tips.SetToolTip(_userAsPassBox, "Try each username as its own password.");
        tips.SetToolTip(_safeBox, "kerbrute: stop as soon as any account comes back locked out.");
        tips.SetToolTip(_forceBox, "DomainPasswordSpray: skip the confirmation prompt.");
        tips.SetToolTip(_downloadBox, "Prepend a download step: iwr for kerbrute.exe, IEX cradle for DomainPasswordSpray.ps1.");
        tips.SetToolTip(_urlBox, "URL to the tool. Default switches with the selected action.");

        Controls.Add(root);

        _actionBox.SelectedIndex = 0;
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

    private void OnActionChanged(object? sender, EventArgs e)
    {
        string action = _actionBox.SelectedItem?.ToString() ?? "";
        string[] show = ActionFields.TryGetValue(action, out var f) ? f : Array.Empty<string>();

        foreach (KeyValuePair<string, Control> kv in _rows)
        {
            kv.Value.Visible = Array.IndexOf(show, kv.Key) >= 0;
        }

        // Switch the default download URL with the tool, unless the user typed a custom one.
        string wanted = action.StartsWith("kerbrute") ? KerbruteUrl : DpsUrl;
        string cur = _urlBox.Text.Trim();
        if (cur.Length == 0 || cur == KerbruteUrl || cur == DpsUrl)
        {
            _urlBox.Text = wanted;
        }
    }

    public CommandResult Generate(CredentialInput credential)
    {
        // credential (shared Credentials tab) is unused: these run before you have any AD credential.
        string action = _actionBox.SelectedItem?.ToString() ?? "";
        if (action.Length == 0)
        {
            return CommandResult.Fail("Please select an action.");
        }

        string Val(string key, TextBox box)
            => (_rows.TryGetValue(key, out var r) && r.Visible) ? box.Text.Trim() : "";

        bool Chk(string key, CheckBox box)
            => _rows.TryGetValue(key, out var r) && r.Visible && box.Checked;

        string script = SprayGenerator.Generate(
            action,
            Val("UserList", _userListBox),
            Val("Password", _passwordBox),
            Val("PasswordList", _passwordListBox),
            Val("Domain", _domainBox),
            Val("DC", _dcBox),
            Val("OutFile", _outFileBox),
            Val("Filter", _filterBox),
            Val("Delay", _delayBox),
            Val("Jitter", _jitterBox),
            Chk("UserAsPass", _userAsPassBox),
            Chk("Safe", _safeBox),
            Chk("Force", _forceBox),
            _downloadBox.Checked,
            _urlBox.Text.Trim());

        return CommandResult.Ok(script);
    }
}
