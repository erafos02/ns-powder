using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Globalization;
using System.Drawing.Drawing2D;

namespace NutrinSports.Admin;

internal static class Program
{
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();
        Application.Run(new AdminForm());
    }
}

internal sealed class AdminForm : Form
{
    private StoreClient? client;
    private readonly TextBox url = new() { Width = 430, UseSystemPasswordChar = true, PlaceholderText = "https://your-project.supabase.co" };
    private readonly TextBox key = new() { Width = 430, UseSystemPasswordChar = true, PlaceholderText = "Public anon key (eyJ...)" };
    private readonly TextBox email = new() { Width = 280, PlaceholderText = "admin@nutrinsports.com" };
    private readonly TextBox password = new() { Width = 280, UseSystemPasswordChar = true, PlaceholderText = "Password" };
    private readonly Button login = new() { Text = "Sign in", AutoSize = true, Enabled = false };
    private readonly CheckBox encryptSignIn = new() { Text = "Encrypt and save sign-in on this Windows account", AutoSize = true, MaximumSize = new Size(360, 0) };
    private readonly Button forgetSignIn = new() { Text = "Forget saved sign-in", AutoSize = true };
    private readonly Button recoverMfa = new() { Text = "Lost authenticator? Recover by email", AutoSize = true };
    private readonly CredentialStore credentialStore = new(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "NutrinSports", "sign-in.dat"), new WindowsCredentialProtector());
    private byte[]? protectedSignIn;
    private bool usingSavedSignIn, signInBusy;
    private string signedInEmail = "";
    private Button? passwordReveal;
    private readonly TabPage overviewTab = new("Overview");
    private readonly OverviewPanel overview = new();
    private StoreClient? overviewLoadingFor;
    private readonly ProgressBar signInProgress = new() { Width = 360, Height = 6, Visible = false, AccessibleName = "Signing in" };
    private readonly Label notice = new() { Width = 105, Height = 54, AutoEllipsis = true, TextAlign = ContentAlignment.MiddleLeft, Tag = "muted" };
    private readonly Label signedInUser = new() { Width = 145, Height = 54, AutoEllipsis = true, TextAlign = ContentAlignment.MiddleLeft, Tag = "muted" };
    private readonly Label loginNotice = new() { AutoSize = true, MaximumSize = new Size(360, 0), Tag = "muted" };
    private readonly Panel loginScreen = new AuthBackdrop { Dock = DockStyle.Fill, AutoScroll = true };
    private readonly TableLayoutPanel workspace = new() { Dock = DockStyle.Fill, Visible = false };
    private readonly FlowLayoutPanel windowControls = new() { Dock = DockStyle.Fill, Height = 34, FlowDirection = FlowDirection.RightToLeft, WrapContents = false, Tag = "card", Visible = false };
    private bool fullScreen;
    private FormBorderStyle windowedBorder;
    private FormWindowState windowedState;
    private Rectangle windowedBounds;
    private Size windowedMinimumSize;
    private Image? brandLogo, loginHero;
    private readonly TabControl tabs = new() { Dock = DockStyle.Fill, Enabled = false };
    private readonly Dictionary<DataGridView, DirectoryPanel> directories = new();
    private DataGridView? draggingGrid;
    private Guid? draggingItem;
    private Point dragStart;
    private bool signingOut, searching, changingContentPage, loadingOrderAlert;
    private int runningOperations;
    private readonly TextBox globalSearch = new() { Width = 145, PlaceholderText = "Search", Margin = new Padding(3, 14, 3, 3) };
    private readonly Button orderAlert = new() { Text = "New orders: —", AutoSize = true, Enabled = false };
    private readonly System.Windows.Forms.Timer orderAlertTimer = new() { Interval = 60_000 };
    private readonly IdleActivityFilter idleActivity = new();
    private readonly System.Windows.Forms.Timer idleTimer = new() { Interval = 10_000 };
    private readonly CheckBox idleLogout = new() { Text = "Auto-logout idle sessions (30 minutes)", AutoSize = true };
    private IdleDraft? idleDraft;
    private readonly string idlePreferencePath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "NutrinSports", "idle-logout.txt");
    private readonly ImagePreviewLoader imageLoader = new();
    private readonly Dictionary<PictureBox, CancellationTokenSource> editorPreviews = new();
    private readonly Dictionary<DataGridView, CancellationTokenSource> listPreviews = new();
    private readonly PictureBox categoryPreview = new() { Width = 300, Height = 120, SizeMode = PictureBoxSizeMode.Zoom, AccessibleName = "Category image preview" };
    private readonly PictureBox slidePreview = new() { Width = 300, Height = 120, SizeMode = PictureBoxSizeMode.Zoom, AccessibleName = "Slide image preview" };
    private readonly Bitmap blankThumbnail = new(1, 1);
    private readonly DataGridView products = Grid("Name", "Price", "Status", "Stock");
    private readonly TextBox name = new(), productNumber = new() { PlaceholderText = "Product number (optional)" }, detail = new(), price = new(), originalPrice = new(), stock = new() { PlaceholderText = "Not recorded" };
    private readonly PictureBox productPreview = new() { Width = 105, Height = 105, SizeMode = PictureBoxSizeMode.Zoom, AccessibleName = "Product image preview" };
    private readonly Label productImageInfo = new() { AutoSize = true, MaximumSize = new Size(300, 0), Tag = "muted", Text = "No image selected" };
    private ProductImage? selectedProductImage;
    private string? productImageUrl, uploadedProductImageUrl;
    private bool productBusy;
    private readonly CheckBox active = new() { Text = "Visible in store", AutoSize = true };
    private Guid? productId;
    private readonly ComboBox productCategory = new() { DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly DataGridView categories = Grid("Name", "Order", "Visible");
    private readonly TextBox categoryName = new(), categoryOrder = new(), categoryImage = new() { ReadOnly = true };
    private readonly CheckBox categoryActive = new() { Text = "Visible in store", AutoSize = true };
    private Guid? categoryId;
    private string? categoryImagePath, selectedCategoryFile;
    private sealed record CategoryChoice(string Name, string? Id) { public override string ToString() => Name; }
    private readonly TextBox orderSearch = new() { Width = 220, PlaceholderText = "Reference or old order ID" };
    private readonly DataGridView slides = Grid("Title", "Order", "Visible");
    private readonly TextBox slideTitle = new(), slideLink = new(), slideOrder = new(), slideImage = new() { ReadOnly = true };
    private readonly CheckBox slideActive = new() { Text = "Visible in store", AutoSize = true };
    private readonly CheckBox slideAutoplay = new() { Text = "Automatically advance slides", AutoSize = true, Enabled = false };
    private readonly NumericUpDown slideInterval = new() { Minimum = 2, Maximum = 120, Value = 6, Width = 65, Enabled = false };
    private readonly Button saveSlideSettings = new() { Text = "Save playback settings", AutoSize = true, Enabled = false };
    private Guid? slideId;
    private string? slideImagePath, selectedSlideFile;
    private readonly DataGridView orders = Grid("Date (UTC)", "Reference", "Customer", "Total", "Status");
    private readonly TextBox orderDetail = new() { Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Both, WordWrap = false, Dock = DockStyle.Fill };
    private readonly ComboBox orderStatus = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 180 };
    private readonly TabPage contentTab = new("Page content");
    private readonly DataGridView contentRows = Grid("Title", "Type", "Order");
    private readonly ComboBox contentPage = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 150 };
    private readonly ComboBox contentKind = new() { DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly TextBox contentTitle = new(), contentBody = new() { Multiline = true, Height = 140, ScrollBars = ScrollBars.Vertical }, contentOrder = new();
    private readonly FlowLayoutPanel contentEdit = new() { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true, Padding = new Padding(12) };
    private Guid? contentId;
    private bool contentBusy, contentLoaded;
    private readonly TabPage methodsTab = new("Contact methods");
    private readonly TabPage securityTab = new("Settings");
    private readonly Label securityStatus = new() { AutoSize = true, Tag = "muted" };
    private readonly Button enableSecurity = new() { Text = "Enable Google Authenticator", AutoSize = true, Tag = "primary" };
    private readonly DataGridView methodRows = Grid("Heading", "Type", "Order", "Visible");
    private readonly ComboBox methodKind = new() { DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly TextBox methodTitle = new(), methodDescription = new(), methodValue = new(), methodBadge = new(), methodNote = new(), methodAction = new(), methodUrl = new(), methodOrder = new();
    private readonly CheckBox methodActive = new() { Text = "Visible on website", AutoSize = true };
    private readonly FlowLayoutPanel methodEdit = new() { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true, Padding = new Padding(12) };
    private Guid? methodId;
    private bool methodsBusy, methodsLoaded;
    private readonly TextBox folder = new() { Width = 480, ReadOnly = true };
    private readonly ComboBox file = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 250 };
    private readonly TreeView websiteFiles = new() { Dock = DockStyle.Fill, HideSelection = false };
    private bool changingTree;
    private readonly TextBox editor = new() { Multiline = true, AcceptsTab = true, AcceptsReturn = true, ScrollBars = ScrollBars.Both, WordWrap = false, Dock = DockStyle.Fill, Font = new Font(FontFamily.GenericMonospace, 10) };
    private bool editorDirty, changingFile;
    private string? currentFile;
    private WebsiteTextDocument? websiteDocument;
    private readonly Label websiteCurrentFile = new() { AutoSize = true, Font = new Font("Segoe UI", 11F, FontStyle.Bold), Text = "No file selected" };
    private readonly Label websiteSaveStatus = new() { AutoSize = true, Tag = "muted", Text = "Choose a website folder and file." };
    private static readonly string[] SiteFiles = ["index.html", "about.html", "products.html", "contact.html", "checkout.html", "account.html", "styles.css", "script.js", "slideshow.js", "page-content.js", "contact-methods.js", "catalog.js", "checkout.js", "account.js", "supabase-config.js"];

    public AdminForm()
    {
        Text = "NutrinSports Administration Console • Admin Portal";
        Width = 1250; Height = 850; MinimumSize = new Size(850, 600); WindowState = FormWindowState.Maximized;
        StartPosition = FormStartPosition.CenterScreen;
        Font = new Font("Segoe UI", 10F);
        using (var stream = typeof(AdminForm).Assembly.GetManifestResourceStream("NutrinSports.Admin.Logo.png")
            ?? throw new InvalidOperationException("The NutrinSports logo is missing from the application."))
        using (var source = Image.FromStream(stream)) brandLogo = new Bitmap(source);
        using (var stream = typeof(AdminForm).Assembly.GetManifestResourceStream("NutrinSports.Admin.SignInHero.png")
            ?? throw new InvalidOperationException("The administration background is missing from the application."))
        using (var source = Image.FromStream(stream)) loginHero = new Bitmap(source);

        var hero = new AuthHero(loginHero, brandLogo) { AccessibleName = "Control the fuel. Administration for inventory, orders and store management.", AccessibleRole = AccessibleRole.Graphic };
        var card = new AuthCard();
        var compactLogo = Logo(180, 82); compactLogo.Visible = false; card.Controls.Add(compactLogo);
        card.Controls.Add(new AuthGatewayTag { Margin = new Padding(3, 2, 3, 8) });
        card.Controls.Add(new Label { Text = "ADMIN SIGN IN", AutoSize = true, Font = new Font("Impact", 26F), Margin = new Padding(3, 0, 3, 2) });
        card.Controls.Add(new Label { Text = "━━ •", AutoSize = true, Tag = "accent", Margin = new Padding(3, 0, 3, 4) });
        card.Controls.Add(new Label { Text = "Enter your credentials to access the NutrinSports management dashboard.", Width = 360, Height = 42, Tag = "muted", Margin = new Padding(3, 0, 3, 7) });
        LoginField(card, "Supabase URL", url);
        LoginField(card, "Anon Key", key);
        LoginField(card, "Email Address", email);
        LoginField(card, "Password", password);
        card.Controls.Add(encryptSignIn);
        login.Text = "SIGN IN TO DASHBOARD  →"; login.AutoSize = false; login.Width = 360; login.Height = 44; login.Tag = "primary";
        login.Margin = new Padding(3, 10, 3, 5);
        recoverMfa.Text = "✉  Lost authenticator? Recover by email"; recoverMfa.AccessibleName = "Lost authenticator? Recover by email";
        forgetSignIn.Text = "♢  Forget saved sign-in"; forgetSignIn.AccessibleName = "Forget saved sign-in";
        foreach (var link in new[] { recoverMfa, forgetSignIn })
        {
            link.Tag = "link"; link.AutoSize = true; link.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            link.MinimumSize = new Size(360, 38); link.TextAlign = ContentAlignment.MiddleLeft;
            link.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
        }
        card.Controls.Add(login); card.Controls.Add(signInProgress); card.Controls.Add(recoverMfa); card.Controls.Add(forgetSignIn); card.Controls.Add(loginNotice);
        loginScreen.Controls.Add(hero); loginScreen.Controls.Add(card); card.BringToFront();
        void CenterCard()
        {
            bool showHero = loginScreen.ClientSize.Width >= 1000;
            int leftWidth = showHero ? loginScreen.ClientSize.Width / 2 : 0;
            hero.Visible = showHero; compactLogo.Visible = !showHero; hero.Bounds = new Rectangle(0, 0, leftWidth, loginScreen.ClientSize.Height);
            card.Location = new Point(Math.Max(16, leftWidth + (loginScreen.ClientSize.Width - leftWidth - card.Width) / 2), Math.Max(16, (loginScreen.ClientSize.Height - card.Height) / 2));
        }
        loginScreen.Resize += (_, _) => CenterCard();
        card.SizeChanged += (_, _) => CenterCard();

        workspace.RowCount = 2; workspace.ColumnCount = 1;
        workspace.RowStyles.Add(new RowStyle(SizeType.AutoSize)); workspace.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        var bar = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, WrapContents = true, Padding = new Padding(20, 6, 20, 6), Tag = "card" };
        bar.Controls.Add(Logo(115, 54));
        bar.Controls.Add(new Label { Text = "ADMIN CONSOLE", AutoSize = true, Font = new Font("Segoe UI", 13F, FontStyle.Bold), Padding = new Padding(14, 14, 14, 0) });
        bar.Controls.Add(notice);
        bar.Controls.Add(globalSearch);
        var searchButton = Button("Search", async (_, _) => await Run(SearchAll)); searchButton.Margin = new Padding(3, 10, 3, 3);
        bar.Controls.Add(searchButton);
        globalSearch.KeyDown += async (_, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; await Run(SearchAll); } };
        orderAlert.Margin = new Padding(3, 10, 3, 3); bar.Controls.Add(orderAlert);
        orderAlert.Click += async (_, _) => await Run(async () =>
        {
            orderSearch.Clear(); await LoadOrders(); tabs.SelectedIndex = 4;
            if (!directories[orders].SelectFilter("new")) MessageBox.Show(this, "There are no new orders.", "Orders", MessageBoxButtons.OK, MessageBoxIcon.Information);
        });
        bar.Controls.Add(signedInUser);
        var signOutButton = Button("Sign out", async (_, _) => await SignOut()); signOutButton.Margin = new Padding(3, 10, 3, 3);
        bar.Controls.Add(signOutButton);
        tabs.TabPages.Add(ProductsTab()); tabs.TabPages.Add(CategoriesTab()); tabs.TabPages.Add(SlidesTab()); tabs.TabPages.Add(OrdersTab()); tabs.TabPages.Add(PageContentTab()); tabs.TabPages.Add(ContactMethodsTab()); tabs.TabPages.Add(WebsiteTab()); tabs.TabPages.Add(SecurityTab());
        tabs.TabPages.Insert(0, BuildOverviewTab());
        tabs.SelectedIndexChanged += async (_, _) => {
            if (client is null) return;
            if (tabs.SelectedTab == contentTab && !contentLoaded) await Run(LoadPageContent);
            if (tabs.SelectedTab == methodsTab && !methodsLoaded) await Run(LoadContactMethods);
        };
        workspace.Controls.Add(bar, 0, 0); workspace.Controls.Add(tabs, 0, 1);
        var contentHost = new Panel { Dock = DockStyle.Fill };
        contentHost.Controls.Add(workspace); contentHost.Controls.Add(loginScreen);
        var shell = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 2, ColumnCount = 1 };
        shell.RowStyles.Add(new RowStyle(SizeType.AutoSize)); shell.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        var closeWindow = WindowButton("×", "Close window", (_, _) => Close());
        var restoreWindow = WindowButton("❐", "Exit full screen (F11)", (_, _) => ToggleFullScreen());
        var minimizeWindow = WindowButton("—", "Minimize window", (_, _) => WindowState = FormWindowState.Minimized);
        windowControls.Controls.Add(closeWindow); windowControls.Controls.Add(restoreWindow); windowControls.Controls.Add(minimizeWindow);
        shell.Controls.Add(windowControls, 0, 0); shell.Controls.Add(contentHost, 0, 1); Controls.Add(shell);
        Load += (_, _) => EnterFullScreen();
        AdminTheme.Apply(this);
        recoverMfa.ForeColor = Color.White; forgetSignIn.ForeColor = Color.White;
        CenterCard();
        AcceptButton = login;
        login.Click += async (_, _) => await SignIn();
        foreach (var input in new[] { url, key, email, password }) input.TextChanged += (_, _) => ProtectSignIn();
        encryptSignIn.CheckedChanged += (_, _) => login.Enabled = encryptSignIn.Checked && protectedSignIn is not null;
        url.Click += (_, _) => RestoreSignIn();
        UpdateSavedSignInControls();
        forgetSignIn.Click += (_, _) => ForgetSignIn();
        recoverMfa.Click += async (_, _) => await RecoverAuthenticator();
        FormClosing += (_, e) => { if ((editorDirty || idleDraft is not null) && !ConfirmDiscard()) e.Cancel = true; };
        Application.AddMessageFilter(idleActivity);
        idleTimer.Tick += async (_, _) =>
        {
            if (client is not null && !signingOut && IdleSessionPolicy.IsExpired(idleLogout.Checked, idleActivity.LastActivity, Environment.TickCount64))
                await SignOut(idle: true);
        };
        idleTimer.Start();
        orderAlertTimer.Tick += async (_, _) => { if (client is not null && runningOperations == 0 && !signingOut) await RefreshOrderAlert(); };
        orderAlertTimer.Start();
        FormClosed += (_, _) =>
        {
            foreach (var request in editorPreviews.Values) request.Cancel();
            foreach (var grid in listPreviews.Keys.ToArray()) ClearThumbnails(grid);
            categoryPreview.Image?.Dispose(); slidePreview.Image?.Dispose(); productPreview.Image?.Dispose(); blankThumbnail.Dispose();
            idleTimer.Stop(); idleTimer.Dispose(); orderAlertTimer.Stop(); orderAlertTimer.Dispose(); Application.RemoveMessageFilter(idleActivity);
            imageLoader.Dispose(); client?.Dispose(); brandLogo?.Dispose(); loginHero?.Dispose();
        };
    }

    private static Button WindowButton(string text, string accessibleName, EventHandler action)
    {
        var button = new Button { Text = text, AccessibleName = accessibleName, Width = 46, Height = 30, Margin = Padding.Empty, Tag = "field-action", TabStop = true };
        button.Click += action;
        return button;
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (keyData == Keys.F11) { ToggleFullScreen(); return true; }
        return base.ProcessCmdKey(ref msg, keyData);
    }

    private void ToggleFullScreen()
    {
        if (fullScreen) ExitFullScreen(); else EnterFullScreen();
    }

    private void EnterFullScreen()
    {
        if (fullScreen) return;
        var screen = Screen.FromControl(this);
        windowedBorder = FormBorderStyle;
        windowedState = WindowState == FormWindowState.Minimized ? FormWindowState.Normal : WindowState;
        windowedBounds = WindowState == FormWindowState.Normal ? Bounds : RestoreBounds;
        windowedMinimumSize = MinimumSize;
        if (windowedBounds.Width <= 0 || windowedBounds.Height <= 0)
            windowedBounds = new Rectangle(screen.WorkingArea.Left, screen.WorkingArea.Top, Math.Min(1250, screen.WorkingArea.Width), Math.Min(850, screen.WorkingArea.Height));
        SuspendLayout();
        try
        {
            WindowState = FormWindowState.Normal;
            FormBorderStyle = FormBorderStyle.None;
            MinimumSize = Size.Empty;
            StartPosition = FormStartPosition.Manual;
            Bounds = screen.Bounds;
            fullScreen = true;
            windowControls.Visible = true;
        }
        finally { ResumeLayout(true); }
    }

    private void ExitFullScreen()
    {
        if (!fullScreen) return;
        SuspendLayout();
        try
        {
            windowControls.Visible = false;
            WindowState = FormWindowState.Normal;
            FormBorderStyle = windowedBorder;
            MinimumSize = windowedMinimumSize;
            Bounds = windowedBounds;
            WindowState = windowedState;
            fullScreen = false;
        }
        finally { ResumeLayout(true); }
    }

    private PictureBox Logo(int width, int height) => new() { Image = brandLogo, Width = width, Height = height, SizeMode = PictureBoxSizeMode.Zoom, Margin = new Padding(0, 0, 0, 6), AccessibleName = "NutrinSports logo" };
    private void LoginField(FlowLayoutPanel panel, string title, TextBox input)
    {
        panel.Controls.Add(new Label { Text = title, Width = 360, Height = 21, Margin = new Padding(3, 2, 3, 0) });
        var row = new AuthInputRow();
        string kind = title switch { "Supabase URL" => "database", "Anon Key" => "key", "Email Address" => "mail", _ => "lock" };
        row.Controls.Add(new AuthInputIcon(kind) { Width = 26, Height = 28, Margin = Padding.Empty, Tag = "input" });
        bool canReveal = SignInFieldPolicy.CanReveal(title);
        input.UseSystemPasswordChar = SignInFieldPolicy.MaskInitially(title);
        input.Width = canReveal ? 260 : kind == "database" ? 300 : 326;
        input.Tag = "flat-input"; input.Margin = new Padding(0, 3, 0, 0); input.AccessibleName = title; row.Controls.Add(input);
        if (canReveal)
        {
            var reveal = new Button { Text = "◉ Show", Width = 66, Height = 28, Margin = Padding.Empty, Tag = "field-action", AccessibleName = $"Show {title}" };
            passwordReveal = reveal;
            reveal.Click += (_, _) =>
            {
                if (credentialStore.HasSavedSignIn || signInBusy || usingSavedSignIn) return;
                input.UseSystemPasswordChar = !input.UseSystemPasswordChar;
                string action = input.UseSystemPasswordChar ? "Show" : "Hide";
                reveal.Text = $"◉ {action}"; reveal.AccessibleName = $"{action} {title}";
            };
            row.Controls.Add(reveal);
        }
        else if (kind == "database")
        {
            var info = new Button { Text = "ⓘ", Width = 28, Height = 28, Margin = Padding.Empty, Tag = "field-action", AccessibleName = "Supabase URL help" };
            info.Click += (_, _) => MessageBox.Show(panel.FindForm(), "Enter your HTTPS Supabase project URL.", "Supabase URL", MessageBoxButtons.OK, MessageBoxIcon.Information);
            row.Controls.Add(info);
        }
        panel.Controls.Add(row);
    }

    private static DataGridView Grid(params string[] columns)
    {
        var grid = new DataGridView { Dock = DockStyle.Fill, ReadOnly = true, AllowUserToAddRows = false, AllowUserToDeleteRows = false, SelectionMode = DataGridViewSelectionMode.FullRowSelect, MultiSelect = false, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill, RowHeadersVisible = false };
        foreach (var column in columns) grid.Columns.Add(column, column);
        return grid;
    }
    private void AddRowActions(DataGridView grid, Func<Task> delete)
    {
        grid.Columns.Add(new DataGridViewButtonColumn { Name = "edit_action", HeaderText = "", Text = "Edit", UseColumnTextForButtonValue = true, FillWeight = 35, FlatStyle = FlatStyle.Flat });
        grid.Columns.Add(new DataGridViewButtonColumn { Name = "delete_action", HeaderText = "", Text = "Delete", UseColumnTextForButtonValue = true, FillWeight = 40, FlatStyle = FlatStyle.Flat });
        grid.CellContentClick += async (_, e) =>
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0 || grid.Columns[e.ColumnIndex].Name is not ("edit_action" or "delete_action")) return;
            grid.ClearSelection(); grid.Rows[e.RowIndex].Selected = true;
            if (grid.Columns[e.ColumnIndex].Name == "delete_action") await Run(delete);
        };
    }
    private void AddThumbnails(DataGridView grid, DirectoryPanel directory, string bucket)
    {
        var column = new DataGridViewImageColumn { Name = "preview_image", HeaderText = "Image", ImageLayout = DataGridViewImageCellLayout.Zoom, FillWeight = 45 };
        column.DefaultCellStyle.NullValue = blankThumbnail;
        grid.Columns.Add(column); column.DisplayIndex = 0;
        directory.VisibleRowsChanged += () => RefreshThumbnails(grid, bucket);
    }
    private void ClearThumbnails(DataGridView grid)
    {
        if (listPreviews.Remove(grid, out var old)) { old.Cancel(); old.Dispose(); }
        if (!grid.Columns.Contains("preview_image")) return;
        foreach (DataGridViewRow row in grid.Rows)
        {
            if (row.Cells["preview_image"].Value is Image image && image != blankThumbnail) image.Dispose();
            row.Cells["preview_image"].Value = null;
        }
    }
    private void RefreshThumbnails(DataGridView grid, string bucket)
    {
        ClearThumbnails(grid);
        var source = new CancellationTokenSource(); listPreviews[grid] = source;
        foreach (DataGridViewRow row in grid.Rows)
            if (row.Visible && row.Tag is JsonObject item && item["image_path"]?.ToString() is { Length: > 0 } path)
                _ = LoadThumbnail(grid, row, bucket, path, source.Token);
    }
    private async Task LoadThumbnail(DataGridView grid, DataGridViewRow row, string bucket, string path, CancellationToken token)
    {
        try
        {
            var image = await imageLoader.LoadAsync(client!.PublicImageUrl(bucket, path), false, 96, token);
            if (token.IsCancellationRequested || IsDisposed || row.DataGridView != grid) { image.Dispose(); return; }
            row.Cells["preview_image"].Value = image;
        }
        catch (Exception ex) when (ex is not OutOfMemoryException) { /* A missing image does not prevent editing the record. */ }
    }
    private void SetEditorPreview(PictureBox box, string bucket, string? path, bool local = false)
    {
        if (editorPreviews.Remove(box, out var old)) { old.Cancel(); old.Dispose(); }
        box.Image?.Dispose(); box.Image = null;
        if (string.IsNullOrWhiteSpace(path)) return;
        var source = new CancellationTokenSource(); editorPreviews[box] = source;
        _ = LoadEditorPreview(box, local ? path : client!.PublicImageUrl(bucket, path), local, source.Token);
    }
    private async Task LoadEditorPreview(PictureBox box, string location, bool local, CancellationToken token)
    {
        try
        {
            var image = await imageLoader.LoadAsync(location, local, 600, token);
            if (token.IsCancellationRequested || IsDisposed) { image.Dispose(); return; }
            box.Image = image; box.AccessibleDescription = "Image preview";
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            if (!token.IsCancellationRequested && !IsDisposed) box.AccessibleDescription = "Image preview unavailable";
        }
    }
    private void AddReordering(DataGridView grid, string directory, Func<Task> reload, Func<string?>? getPage = null)
    {
        foreach (DataGridViewColumn column in grid.Columns) column.SortMode = DataGridViewColumnSortMode.NotSortable;
        var handle = new DataGridViewTextBoxColumn { Name = "drag_handle", HeaderText = "↕", FillWeight = 20, ReadOnly = true, SortMode = DataGridViewColumnSortMode.NotSortable };
        handle.DefaultCellStyle.NullValue = "⋮⋮";
        grid.Columns.Add(handle); handle.DisplayIndex = 0; grid.AllowDrop = true;
        grid.MouseDown += (_, e) =>
        {
            var hit = grid.HitTest(e.X, e.Y);
            draggingItem = null; draggingGrid = null;
            if (e.Button == MouseButtons.Left && hit.ColumnIndex == handle.Index && hit.RowIndex >= 0 &&
                grid.Rows[hit.RowIndex].Tag is JsonObject row && Guid.TryParse(row["id"]?.ToString(), out var id))
            { draggingGrid = grid; draggingItem = id; dragStart = e.Location; }
        };
        grid.MouseMove += (_, e) =>
        {
            if (e.Button != MouseButtons.Left || draggingGrid != grid || !draggingItem.HasValue) return;
            var threshold = SystemInformation.DragSize;
            if (Math.Abs(e.X - dragStart.X) < threshold.Width / 2 && Math.Abs(e.Y - dragStart.Y) < threshold.Height / 2) return;
            try { grid.DoDragDrop(draggingItem.Value.ToString(), DragDropEffects.Move); }
            finally { draggingGrid = null; draggingItem = null; }
        };
        grid.DragOver += (_, e) => { e.Effect = draggingGrid == grid && draggingItem.HasValue ? DragDropEffects.Move : DragDropEffects.None; };
        grid.DragDrop += async (_, e) =>
        {
            if (draggingGrid != grid || !draggingItem.HasValue) return;
            var point = grid.PointToClient(new Point(e.X, e.Y));
            var hit = grid.HitTest(point.X, point.Y);
            if (hit.RowIndex < 0 || grid.Rows[hit.RowIndex].Tag is not JsonObject target || !Guid.TryParse(target["id"]?.ToString(), out var before) || before == draggingItem) return;
            var source = draggingItem.Value;
            var bounds = grid.GetRowDisplayRectangle(hit.RowIndex, false);
            bool after = point.Y >= bounds.Top + bounds.Height / 2;
            var page = getPage?.Invoke();
            tabs.Enabled = false;
            try
            {
                await Run(async () =>
                {
                    await client!.Request("/rest/v1/rpc/move_directory_item", HttpMethod.Post, new { p_directory = directory, p_item = source, p_before = before, p_page = page, p_after = after });
                    await reload();
                });
            }
            finally { tabs.Enabled = true; }
        };
    }
    private static Button Button(string text, EventHandler action)
    {
        var button = new Button { Text = text, AutoSize = true }; if (text.StartsWith("New ", StringComparison.OrdinalIgnoreCase)) button.Tag = "primary"; button.Click += action; return button;
    }
    private static void Field(FlowLayoutPanel panel, string title, Control input)
    {
        var label = new Label { Text = title, AutoSize = false, Height = 22, Margin = new Padding(3, 9, 3, 2) };
        void ResizeField() { var width = Math.Max(210, panel.ClientSize.Width - panel.Padding.Horizontal - 28); label.Width = width; input.Width = width; }
        panel.Controls.Add(label); panel.Controls.Add(input); panel.Resize += (_, _) => ResizeField(); ResizeField();
    }
    private async Task Run(Func<Task> action)
    {
        runningOperations++;
        try { notice.Text = "Working…"; await action(); notice.Text = "Ready"; }
        catch (Exception ex) { notice.Text = ex.Message; MessageBox.Show(this, ex.Message, "Administration", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
        finally { runningOperations--; }
    }
    private async Task SignIn()
    {
        if (signInBusy || !encryptSignIn.Checked || protectedSignIn is null)
        {
            loginNotice.Text = "Select encrypted local sign-in before signing in.";
            return;
        }
        signInBusy = true;
        UpdateSavedSignInControls();
        login.Enabled = false;
        signInProgress.Style = ProgressBarStyle.Marquee;
        signInProgress.Visible = true;
        encryptSignIn.Enabled = forgetSignIn.Enabled = recoverMfa.Enabled = url.Enabled = key.Enabled = email.Enabled = password.Enabled = false;
        loginNotice.Text = "Signing in…";
        try
        {
            var snapshot = protectedSignIn;
            var details = credentialStore.Unprotect(snapshot);
            if (idleDraft is not null && !idleDraft.MatchesIdentity(details.Url, details.Email))
                throw new InvalidOperationException("Sign in to the previous account to recover its unsaved website edits.");
            var next = await AdminLogin.Authenticate(details.Url, details.Key, details.Email, details.Password, encryptSignIn.Checked,
                requestMfaCode: () => Task.FromResult(PromptCode("Authenticator verification", "Enter the six-digit code from Google Authenticator.")));
            try { credentialStore.Save(snapshot); }
            catch
            {
                next.Dispose();
                throw new InvalidOperationException("Could not save the encrypted sign-in on this Windows account. Check local storage and try again.");
            }
            client?.Dispose(); client = next; signedInEmail = details.Email; signedInUser.Text = SignInFieldPolicy.MaskEmail(details.Email); password.Clear(); contentLoaded = false; methodsLoaded = false;
            UpdateSecurityStatus(); idleActivity.Reset(); RestoreIdleDraft();
            slideAutoplay.Enabled = slideInterval.Enabled = saveSlideSettings.Enabled = false;
            tabs.Enabled = false;
            loginScreen.Visible = false; workspace.Visible = true;
            AcceptButton = null;
            tabs.SelectedTab = overviewTab;
            bool openSettings = !client.HasVerifiedAuthenticator && AuthDialogs.ShowSecurityWarning(this) == DialogResult.OK;
            await LoadOverview();
            try { await Run(async () => { await LoadCategories(); await LoadProducts(); await LoadOrders(); await LoadSlides(); await LoadSlideSettings(); }); }
            finally { tabs.Enabled = true; if (openSettings) tabs.SelectedTab = securityTab; }
        }
        catch (Exception ex)
        {
            loginNotice.Text = ex.Message;
        }
        finally
        {
            encryptSignIn.Enabled = forgetSignIn.Enabled = recoverMfa.Enabled = url.Enabled = key.Enabled = email.Enabled = password.Enabled = true;
            signInBusy = false;
            signInProgress.Visible = false;
            signInProgress.Style = ProgressBarStyle.Blocks;
            UpdateSavedSignInControls();
        }
    }

    private TabPage BuildOverviewTab()
    {
        overview.RefreshRequested += async (_, _) => await LoadOverview();
        overview.ProductsRequested += (_, _) => tabs.SelectedIndex = 1;
        overview.CategoriesRequested += (_, _) => tabs.SelectedIndex = 2;
        overview.OrdersRequested += (_, _) => tabs.SelectedIndex = 4;
        overviewTab.Controls.Add(overview);
        return overviewTab;
    }

    private async Task LoadOverview()
    {
        if (client is not { } source || ReferenceEquals(overviewLoadingFor, source)) return;
        overviewLoadingFor = source;
        overview.SetLoading();
        try
        {
            var counts = await source.LoadOverview();
            if (ReferenceEquals(client, source)) overview.SetCounts(counts);
        }
        catch
        {
            if (ReferenceEquals(client, source)) overview.SetError();
        }
        finally { if (ReferenceEquals(overviewLoadingFor, source)) overviewLoadingFor = null; }
    }

    private async Task SearchAll()
    {
        if (searching || client is null) return;
        if (runningOperations > 1 || contentBusy || methodsBusy) throw new InvalidOperationException("Wait for the current operation to finish before searching.");
        string query = globalSearch.Text.Trim();
        if (query.Length < 2) throw new ArgumentException("Enter at least two characters to search.");
        searching = true; tabs.Enabled = false;
        try
        {
            var searches = new Dictionary<string, string>
            {
                ["Products"] = "products?select=id,name&order=name.asc,id.asc",
                ["Categories"] = "categories?select=id,name&order=sort_order.asc,name.asc,id.asc",
                ["Slides"] = "slides?select=id,title&order=sort_order.asc,id.asc",
                ["Orders"] = "orders?select=id,reference_id,customer&order=created_at.desc,id.asc",
                ["Page content"] = "page_content?select=id,page,title&order=sort_order.asc,id.asc",
                ["Contact methods"] = "contact_methods?select=id,title&order=sort_order.asc,id.asc"
            };
            var data = new Dictionary<string, List<JsonObject>>();
            foreach (var (label, path) in searches)
            {
                var separator = path.IndexOf('?');
                data[label] = label == "Products" ? await ProductService.Load(client) : await client.GetAll(path[..separator], path[(separator + 1)..]);
            }
            var results = AdminSearch.Find(query, data);
            if (results.Count == 0) { MessageBox.Show(this, "No matching records found.", "Search", MessageBoxButtons.OK, MessageBoxIcon.Information); return; }
            using var dialog = new Form { Text = "Search results (up to 100)", Width = 620, Height = 480, StartPosition = FormStartPosition.CenterParent };
            var list = new ListBox { Dock = DockStyle.Fill, IntegralHeight = false };
            foreach (var result in results) list.Items.Add(result);
            list.SelectedIndex = 0;
            var open = new Button { Text = "Open", Dock = DockStyle.Bottom, Height = 42, Tag = "primary", DialogResult = DialogResult.OK };
            list.DoubleClick += (_, _) => { if (list.SelectedItem is not null) dialog.DialogResult = DialogResult.OK; };
            dialog.Controls.Add(list); dialog.Controls.Add(open); dialog.AcceptButton = open; AdminTheme.Apply(dialog);
            if (dialog.ShowDialog(this) == DialogResult.OK && list.SelectedItem is AdminSearchResult selection)
                await OpenSearchResult(selection);
        }
        finally { tabs.Enabled = client is not null; searching = false; }
    }
    private async Task OpenSearchResult(AdminSearchResult result)
    {
        DataGridView grid;
        int tab;
        switch (result.Directory)
        {
            case "Products": await LoadProducts(); grid = products; tab = 0; break;
            case "Categories": await LoadCategories(); grid = categories; tab = 1; break;
            case "Slides": await LoadSlides(); grid = slides; tab = 2; break;
            case "Orders": orderSearch.Clear(); await LoadOrders(); grid = orders; tab = 3; break;
            case "Page content":
                if (result.Page is not ("about" or "contact")) throw new InvalidOperationException("This page is unavailable.");
                changingContentPage = true;
                try { contentPage.SelectedItem = result.Page; } finally { changingContentPage = false; }
                await LoadPageContent(); grid = contentRows; tab = 4; break;
            case "Contact methods": await LoadContactMethods(); grid = methodRows; tab = 5; break;
            default: throw new InvalidOperationException("This result is unavailable.");
        }
        tabs.SelectedIndex = tab + 1;
        if (!directories[grid].RevealRecord(result.Id)) throw new InvalidOperationException("This record is no longer available. Refresh and search again.");
    }

    private async Task SignOut(bool idle = false)
    {
        if (productBusy)
        {
            if (!idle) MessageBox.Show(this, "Wait for the product operation to finish.", "Product", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        if (signingOut || (!idle && searching) || (!idle && editorDirty && !ConfirmDiscard())) return;
        if (idle && editorDirty)
            idleDraft = new IdleDraft(url.Text.Trim(), signedInEmail.Trim(), folder.Text, currentFile, websiteDocument?.GetText(editor.Text) ?? editor.Text);
        if (idle) foreach (Form dialog in OwnedForms) dialog.Close();
        signingOut = true; tabs.Enabled = false; editorDirty = false;
        workspace.Visible = false; loginScreen.Visible = true; loginScreen.Enabled = false;
        string message = idle ? "Signed out after 30 minutes of inactivity." : "Signed out.";
        try { if (client is not null) await client.SignOutCurrent(); }
        catch { message = "Signed out locally. The server session could not be revoked; its access token may remain valid until expiry."; }
        foreach (var grid in listPreviews.Keys.ToArray()) ClearThumbnails(grid);
        SetEditorPreview(categoryPreview, "categories", null); SetEditorPreview(slidePreview, "slides", null); ResetProductImage();
        client?.Dispose(); client = null; tabs.Enabled = false; orderAlert.Text = "New orders: —"; orderAlert.Enabled = false;
        foreach (var grid in new[] { products, categories, slides, orders, contentRows, methodRows }) grid.Rows.Clear();
        orderDetail.Clear(); editor.Clear(); folder.Clear(); currentFile = null; websiteDocument = null; editorDirty = false; UpdateWebsiteStatus();
        signedInEmail = "";
        overview.Reset();
        ResetSignInFields();
        workspace.Visible = false; loginScreen.Visible = true; loginScreen.Enabled = true; loginNotice.Text = message; AcceptButton = login; signingOut = false;
    }

    private void RestoreIdleDraft()
    {
        if (idleDraft is null) return;
        var draft = idleDraft;
        folder.Text = draft.Folder; ReloadWebsiteTree();
        websiteDocument = new WebsiteTextDocument(draft.Content);
        changingFile = true; file.SelectedItem = draft.File; editor.Text = websiteDocument.DisplayText; changingFile = false;
        currentFile = draft.File; editorDirty = true; SyncWebsiteTree(); UpdateWebsiteStatus(); idleDraft = null;
        notice.Text = "Unsaved website edits restored.";
    }
    private void LoadIdlePreference()
    {
        try { idleLogout.Checked = !File.Exists(idlePreferencePath) || !string.Equals(File.ReadAllText(idlePreferencePath).Trim(), "false", StringComparison.OrdinalIgnoreCase); }
        catch { idleLogout.Checked = true; }
    }
    private void SaveIdlePreference()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(idlePreferencePath)!);
            File.WriteAllText(idlePreferencePath, idleLogout.Checked ? "true" : "false");
            idleActivity.Reset();
        }
        catch { MessageBox.Show(this, "Could not save the idle logout preference on this device.", "Settings", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
    }

    private void UpdateSavedSignInControls()
    {
        bool canReveal = SignInFieldPolicy.CanReveal("Password", credentialStore.HasSavedSignIn || usingSavedSignIn);
        if (!canReveal || signInBusy) password.UseSystemPasswordChar = true;
        if (passwordReveal is not null)
        {
            passwordReveal.Visible = canReveal;
            passwordReveal.Enabled = !signInBusy;
            if (password.UseSystemPasswordChar) { passwordReveal.Text = "◉ Show"; passwordReveal.AccessibleName = "Show Password"; }
        }
        url.ReadOnly = key.ReadOnly = email.ReadOnly = password.ReadOnly = usingSavedSignIn;
        login.Enabled = !signInBusy && encryptSignIn.Checked && protectedSignIn is not null;
    }

    private void ProtectSignIn()
    {
        if (usingSavedSignIn) return;
        try
        {
            protectedSignIn = credentialStore.Protect(new SignInDetails(url.Text, key.Text, email.Text, password.Text));
            loginNotice.Text = "";
        }
        catch
        {
            protectedSignIn = null;
            loginNotice.Text = "Windows could not encrypt the sign-in details. Sign in to Windows and try again.";
        }
        UpdateSavedSignInControls();
    }

    private void RestoreSignIn()
    {
        if (signInBusy || !credentialStore.HasSavedSignIn || url.TextLength != 0 || key.TextLength != 0 || email.TextLength != 0 || password.TextLength != 0) return;
        try
        {
            var snapshot = credentialStore.LoadProtected();
            var details = credentialStore.Unprotect(snapshot);
            usingSavedSignIn = true;
            UpdateSavedSignInControls();
            protectedSignIn = snapshot;
            url.Text = details.Url; key.Text = details.Key;
            email.Text = SignInFieldPolicy.MaskEmail(details.Email); password.Text = "••••••••";
            UpdateSavedSignInControls();
        }
        catch { loginNotice.Text = "Could not open saved sign-in. Use Forget saved sign-in to start again."; }
    }

    private void ResetSignInFields()
    {
        usingSavedSignIn = false;
        password.UseSystemPasswordChar = true;
        url.Clear(); key.Clear(); email.Clear(); password.Clear();
        encryptSignIn.Checked = false;
        ProtectSignIn();
    }

    private void ForgetSignIn()
    {
        try
        {
            credentialStore.Delete();
            ResetSignInFields();
            loginNotice.Text = "Saved sign-in removed.";
        }
        catch { loginNotice.Text = "Could not remove the saved sign-in. Check local storage and try again."; }
    }

    private string? PromptCode(string title, string message)
    {
        using var dialog = new Form { Text = title, Width = 520, Height = 300, MinimumSize = new Size(450, 250), StartPosition = FormStartPosition.CenterParent };
        var content = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true, Padding = new Padding(20) };
        content.Controls.Add(new Label { Text = message, Width = 440, AutoSize = true, MaximumSize = new Size(440, 0) });
        var input = new TextBox { Width = 300, MaxLength = 10, Margin = new Padding(3, 12, 3, 12) };
        content.Controls.Add(input);
        var submit = new Button { Text = "Verify", DialogResult = DialogResult.OK, AutoSize = true, Tag = "primary" };
        content.Controls.Add(submit);
        dialog.Controls.Add(content); dialog.AcceptButton = submit; AdminTheme.Apply(dialog);
        return dialog.ShowDialog(this) == DialogResult.OK ? input.Text.Trim() : null;
    }

    private string? PromptAuthenticatorSetup(string secret, string? provisioningUri)
    {
        using var dialog = new Form { Text = "Set up Google Authenticator", Width = 560, Height = Math.Min(760, Screen.FromControl(this).WorkingArea.Height - 40), StartPosition = FormStartPosition.CenterParent };
        var content = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true, Padding = new Padding(20) };
        void AddText(string text) => content.Controls.Add(new Label { Text = text, AutoSize = true, MaximumSize = new Size(475, 0), Margin = new Padding(3, 5, 3, 7) });
        AddText("Scan this QR code with Google Authenticator, or use the setup key below.");

        Bitmap? image = null;
        try
        {
            var png = AuthenticatorSetup.CreateQrCode(secret, provisioningUri);
            if (png is not null)
            {
                using var stream = new MemoryStream(png);
                using var source = Image.FromStream(stream);
                image = new Bitmap(source);
                content.Controls.Add(new PictureBox { Image = image, Width = 256, Height = 256, SizeMode = PictureBoxSizeMode.Zoom, AccessibleName = "Authenticator setup QR code" });
            }
        }
        catch (Exception) { /* Manual setup remains available if the QR code cannot be displayed. */ }
        if (image is null) AddText("QR code unavailable. Use the setup key instead.");
        using var qrImage = image;

        AddText("Setup key:");
        var keyField = new TextBox { Text = secret, ReadOnly = true, Width = 450, UseSystemPasswordChar = true };
        content.Controls.Add(keyField);
        var reveal = new CheckBox { Text = "Show setup key", AutoSize = true };
        reveal.CheckedChanged += (_, _) => keyField.UseSystemPasswordChar = !reveal.Checked;
        content.Controls.Add(reveal);
        var save = new Button { Text = "Save setup key", AutoSize = true };
        save.Click += (_, _) =>
        {
            using var fileDialog = new SaveFileDialog { Title = "Save authenticator setup key", FileName = "nutrinsports-authenticator-key.txt", Filter = "Text files (*.txt)|*.txt", DefaultExt = "txt", AddExtension = true, OverwritePrompt = true };
            if (fileDialog.ShowDialog(dialog) != DialogResult.OK) return;
            try { File.WriteAllText(fileDialog.FileName, AuthenticatorSetup.ExportKey(secret), new UTF8Encoding(false)); }
            catch (Exception) { MessageBox.Show(dialog, "Could not save the setup key. Choose another location and try again.", "Save failed", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
        };
        content.Controls.Add(save);
        AddText("The QR code and saved key are private. Anyone with them can generate your codes. The file is unencrypted; keep it secure. Finish verification to activate this key.");
        AddText("Enter the six-digit code shown in Google Authenticator:");
        var code = new TextBox { Width = 250, MaxLength = 6 };
        content.Controls.Add(code);
        var verify = new Button { Text = "Verify", DialogResult = DialogResult.OK, AutoSize = true, Tag = "primary" };
        content.Controls.Add(verify);
        dialog.Controls.Add(content); dialog.AcceptButton = verify; AdminTheme.Apply(dialog);
        return dialog.ShowDialog(this) == DialogResult.OK ? code.Text.Trim() : null;
    }

    private TabPage SecurityTab()
    {
        enableSecurity.Click += async (_, _) => await Run(EnableAuthenticator);
        LoadIdlePreference();
        idleLogout.CheckedChanged += (_, _) => SaveIdlePreference();
        var revoke = Button("Revoke all other sessions", async (_, _) => await Run(RevokeOtherSessions));
        var change = Button("Update password", async (_, _) => await Run(ChangePassword));
        securityTab.Controls.Add(new SecuritySettingsPanel(securityStatus, enableSecurity, idleLogout, revoke, change));
        return securityTab;
    }

    private void UpdateSecurityStatus()
    {
        securityStatus.Text = client is null ? "Status unavailable" : client.HasVerifiedAuthenticator ? "Enabled" : "Not enabled";
        securityStatus.ForeColor = client is null ? Color.FromArgb(173, 173, 183) : client.HasVerifiedAuthenticator ? Color.FromArgb(92, 207, 139) : Color.FromArgb(255, 207, 25);
        enableSecurity.Enabled = client is not null && !client.HasVerifiedAuthenticator;
    }

    private async Task RevokeOtherSessions()
    {
        if (MessageBox.Show(this, "Sign out all other sessions for this account?", "Revoke sessions", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        await client!.RevokeOtherSessions();
        MessageBox.Show(this, "Other sessions were signed out. Existing access tokens may remain valid until they expire.", "Sessions", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }
    private async Task ChangePassword()
    {
        using var dialog = new Form { Text = "Update password", Width = 470, Height = 280, StartPosition = FormStartPosition.CenterParent, FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false, MinimizeBox = false };
        var panel = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, Padding = new Padding(16), AutoScroll = true };
        var next = new TextBox { Width = 390, UseSystemPasswordChar = true };
        var confirm = new TextBox { Width = 390, UseSystemPasswordChar = true };
        panel.Controls.Add(new Label { Text = "New password", AutoSize = true }); panel.Controls.Add(next);
        panel.Controls.Add(new Label { Text = "Confirm password", AutoSize = true }); panel.Controls.Add(confirm);
        panel.Controls.Add(new Label { Text = "At least 12 characters, with an uppercase letter, number and symbol.", Width = 400, Height = 38, Tag = "muted" });
        var submit = new Button { Text = "Update password", AutoSize = true, DialogResult = DialogResult.OK, Tag = "primary" };
        panel.Controls.Add(submit); dialog.Controls.Add(panel); dialog.AcceptButton = submit; AdminTheme.Apply(dialog);
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        if (next.Text != confirm.Text) throw new ArgumentException("Passwords do not match.");
        if (!PasswordPolicy.IsValid(next.Text)) throw new ArgumentException("Password must be at least 12 characters and include an uppercase letter, number and symbol.");
        await client!.ChangePassword(next.Text);
        try
        {
            var updated = credentialStore.Protect(new SignInDetails(url.Text, key.Text, signedInEmail, next.Text));
            credentialStore.Save(updated); protectedSignIn = updated;
            MessageBox.Show(this, "Password updated and encrypted sign-in refreshed.", "Password updated", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch
        {
            try { credentialStore.Delete(); } catch { }
            MessageBox.Show(this, "Password updated, but saved sign-in could not be refreshed. Sign in with the new password next time.", "Password updated", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private async Task EnableAuthenticator()
    {
        if ((await client!.GetFactors()).Any(f => f["status"]?.ToString() == "verified"))
            throw new InvalidOperationException("This account already has a verified second factor.");
        var factor = await client.EnrollTotp();
        while (true)
        {
            var code = PromptAuthenticatorSetup(factor.Secret, factor.Uri);
            if (code is null)
            {
                await client.DeleteFactor(factor.Id);
                return;
            }
            try
            {
                await client.VerifyFactor(factor.Id, code);
                UpdateSecurityStatus();
                MessageBox.Show(this, "Google Authenticator is enabled for your account.", "2FA enabled", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            catch (Exception ex) { MessageBox.Show(this, ex.Message, "Verification failed", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
        }
    }

    private async Task RecoverAuthenticator()
    {
        if (signInBusy || !encryptSignIn.Checked || protectedSignIn is null)
        {
            loginNotice.Text = "Enter your sign-in details and select encrypted local sign-in first.";
            return;
        }
        signInBusy = true;
        UpdateSavedSignInControls();
        encryptSignIn.Enabled = forgetSignIn.Enabled = recoverMfa.Enabled = login.Enabled = url.Enabled = key.Enabled = email.Enabled = password.Enabled = false;
        try
        {
            var details = credentialStore.Unprotect(protectedSignIn);
            using var recoveryClient = new StoreClient(details.Url, details.Key);
            loginNotice.Text = "Sending recovery code…";
            await recoveryClient.RecoverMfa("send", details.Email.Trim(), details.Password);
            using var dialog = new RecoveryDialog(details.Email.Trim(),
                code => recoveryClient.RecoverMfa("verify", details.Email.Trim(), details.Password, code),
                () => recoveryClient.RecoverMfa("send", details.Email.Trim(), details.Password));
            loginNotice.Text = "";
            loginNotice.Text = dialog.ShowDialog(this) == DialogResult.OK
                ? "Authenticator removed. Sign in and enable it again in Settings."
                : "Recovery cancelled.";
        }
        catch (Exception ex) { loginNotice.Text = ex.Message; }
        finally
        {
            encryptSignIn.Enabled = forgetSignIn.Enabled = recoverMfa.Enabled = url.Enabled = key.Enabled = email.Enabled = password.Enabled = true;
            signInBusy = false;
            UpdateSavedSignInControls();
        }
    }

    private TabPage ProductsTab()
    {
        var tab = new TabPage("Products") { Padding = new Padding(24, 22, 24, 22) };
        var split = new SplitContainer { Dock = DockStyle.Fill, Width = 1100, SplitterDistance = 650, SplitterWidth = 20 };
        var controls = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, WrapContents = false };
        var refreshProducts = Button("↻  Refresh", async (_, _) => await Run(LoadProducts));
        var newProduct = Button("+  New product", (_, _) => { products.ClearSelection(); ClearProduct(); });
        newProduct.Tag = "primary";
        controls.Controls.Add(refreshProducts); controls.Controls.Add(newProduct);
        var directory = new DirectoryPanel("Product Catalog", products, controls, p => (productCategory.Items.Cast<CategoryChoice>().FirstOrDefault(c => c.Id == p["category_id"]?.ToString())?.Name ?? "No category"), 6, productLayout: true);
        directories[products] = directory;
        AddRowActions(products, DeleteProduct);
        ConfigureProductGrid(products); products.Tag = "product-grid";
        products.Columns[0].HeaderText = "PRODUCT NAME"; products.Columns[0].FillWeight = 200;
        products.Columns[1].HeaderText = "PRICE (INR)"; products.Columns[2].HeaderText = "STATUS"; products.Columns[3].HeaderText = "STOCK";
        var edit = new Panel { Dock = DockStyle.Fill, AutoScroll = true, Padding = new Padding(16), Tag = "card" };
        var form = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, ColumnCount = 2, Tag = "card" };
        form.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50)); form.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        ProductSpan(form, new Label { Text = "CATALOG   /   PRODUCT DETAILS", AutoSize = true, Font = new Font("Segoe UI", 9F, FontStyle.Bold), Tag = "accent", Margin = new Padding(3, 2, 3, 6) });
        ProductSpan(form, new Label { Text = "Product details", AutoSize = true, Font = new Font("Segoe UI", 17F, FontStyle.Bold), Margin = new Padding(3, 0, 3, 2) });
        ProductSpan(form, new Label { Text = "Create or update an item in your store.", AutoSize = true, Font = new Font("Segoe UI", 9F), Tag = "muted", Margin = new Padding(3, 2, 3, 12) });
        ProductSpan(form, new Label { Text = "PRODUCT INFORMATION", AutoSize = true, Font = new Font("Segoe UI", 9F, FontStyle.Bold), Tag = "muted", Margin = new Padding(3, 6, 3, 2) });
        detail.Multiline = true; detail.Height = 65; detail.ScrollBars = ScrollBars.Vertical;
        ProductField(form, "Product Name", name); ProductField(form, "Product Number", productNumber); ProductField(form, "Description", detail);
        ProductPair(form, "Price (INR)", price, "Original Price (Optional)", originalPrice);
        ProductField(form, "Stock Quantity (Optional)", stock);
        ProductSpan(form, new Label { Text = "PRODUCT IMAGE", AutoSize = true, Font = new Font("Segoe UI", 9F, FontStyle.Bold), Tag = "muted", Margin = new Padding(3, 14, 3, 4) });
        var imageBlock = new TableLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, ColumnCount = 2, Tag = "inset", Padding = new Padding(10), Margin = new Padding(3, 0, 3, 4) };
        imageBlock.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 115)); imageBlock.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        var imageControls = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, FlowDirection = FlowDirection.TopDown, WrapContents = false, Tag = "inset" };
        imageControls.Controls.Add(productImageInfo);
        imageControls.Controls.Add(new Label { Text = "Recommended: 1200 × 1200 px (square)\nJPG, PNG or WebP • Max 10 MB • Up to 16 MP\nImages fit without cropping.", AutoSize = true, MaximumSize = new Size(330, 0), Tag = "muted", Margin = new Padding(3, 4, 3, 5) });
        var imageButtons = new FlowLayoutPanel { AutoSize = true, WrapContents = true, Tag = "inset" };
        imageButtons.Controls.Add(Button("Choose Image", async (_, _) => await Run(ChooseProductImage)));
        imageButtons.Controls.Add(Button("Remove Image", (_, _) => ResetProductImage()));
        imageControls.Controls.Add(imageButtons);
        imageBlock.Controls.Add(productPreview, 0, 0); imageBlock.Controls.Add(imageControls, 1, 0); ProductSpan(form, imageBlock);
        ProductSpan(form, new Label { Text = "STORE VISIBILITY", AutoSize = true, Font = new Font("Segoe UI", 9F, FontStyle.Bold), Tag = "muted", Margin = new Padding(3, 13, 3, 2) });
        ProductField(form, "Category", productCategory); ProductSpan(form, active);
        var save = Button("Save Product", async (_, _) => await Run(SaveProduct));
        var delete = Button("Delete Product", async (_, _) => await Run(DeleteProduct));
        save.Dock = DockStyle.Fill; delete.Dock = DockStyle.Fill; save.Height = delete.Height = 40;
        int buttonRow = form.RowCount++; form.RowStyles.Add(new RowStyle(SizeType.AutoSize)); form.Controls.Add(save, 0, buttonRow); form.Controls.Add(delete, 1, buttonRow);
        ProductSpan(form, new Label { Text = "Products used in orders cannot be deleted. Hide them instead. Recorded stock does not change checkout.", AutoSize = true, MaximumSize = new Size(430, 0), Tag = "muted", Margin = new Padding(3, 6, 3, 3) });
        edit.Controls.Add(form); products.SelectionChanged += (_, _) => SelectProduct();
        var listCard = new ProductCardPanel(); listCard.Controls.Add(directory);
        var editCard = new ProductCardPanel(); editCard.Controls.Add(edit);
        split.Panel1.Controls.Add(listCard); split.Panel2.Controls.Add(editCard); tab.Controls.Add(split); return tab;
    }
    private static void ConfigureProductGrid(DataGridView grid)
    {
        grid.CellPainting += (_, e) =>
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0 || e.Graphics is null) return;
            string column = grid.Columns[e.ColumnIndex].Name;
            if (column is "edit_action" or "delete_action")
            {
                e.PaintBackground(e.CellBounds, true);
                using var iconFont = new Font("Segoe MDL2 Assets", 11F);
                TextRenderer.DrawText(e.Graphics, column == "edit_action" ? "\uE70F" : "\uE74D", iconFont, e.CellBounds,
                    Color.FromArgb(173, 173, 183), TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                e.Handled = true; return;
            }
            if (e.ColumnIndex != 2 || e.Value is not string status) return;
            e.PaintBackground(e.CellBounds, true);
            bool visible = status == "Active";
            var chip = new Rectangle(e.CellBounds.Left + 8, e.CellBounds.Top + (e.CellBounds.Height - 22) / 2, Math.Min(76, Math.Max(34, e.CellBounds.Width - 16)), 22);
            using var shape = new GraphicsPath();
            shape.AddArc(chip.Left, chip.Top, chip.Height, chip.Height, 90, 180);
            shape.AddArc(chip.Right - chip.Height, chip.Top, chip.Height, chip.Height, 270, 180); shape.CloseFigure();
            var fillColor = visible ? Color.FromArgb(24, 55, 40) : Color.FromArgb(42, 43, 51);
            var textColor = visible ? Color.FromArgb(92, 207, 139) : Color.FromArgb(170, 173, 185);
            using var brush = new SolidBrush(fillColor); using var border = new Pen(visible ? Color.FromArgb(40, 95, 62) : Color.FromArgb(67, 68, 77));
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias; e.Graphics.FillPath(brush, shape); e.Graphics.DrawPath(border, shape);
            TextRenderer.DrawText(e.Graphics, "● " + status, e.CellStyle?.Font ?? grid.Font, chip, textColor,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
            e.Handled = true;
        };
    }
    private static void ProductSpan(TableLayoutPanel form, Control control)
    {
        int row = form.RowCount++; form.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        form.Controls.Add(control, 0, row); form.SetColumnSpan(control, 2);
    }
    private static void ProductField(TableLayoutPanel form, string label, Control input)
    {
        ProductSpan(form, new Label { Text = label, AutoSize = true, Margin = new Padding(3, 9, 3, 3) });
        input.Dock = DockStyle.Fill; ProductSpan(form, input);
    }
    private static void ProductPair(TableLayoutPanel form, string firstLabel, Control first, string secondLabel, Control second)
    {
        int labelRow = form.RowCount++; form.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        form.Controls.Add(new Label { Text = firstLabel, AutoSize = true, Margin = new Padding(3, 9, 3, 3) }, 0, labelRow);
        form.Controls.Add(new Label { Text = secondLabel, AutoSize = true, Margin = new Padding(3, 9, 3, 3) }, 1, labelRow);
        int inputRow = form.RowCount++; form.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        first.Dock = DockStyle.Fill; second.Dock = DockStyle.Fill; form.Controls.Add(first, 0, inputRow); form.Controls.Add(second, 1, inputRow);
    }
    private async Task LoadProducts()
    {
        var rows = await ProductService.Load(client!);
        products.Rows.Clear();
        foreach (var p in rows)
        {
            int index = products.Rows.Add(p["name"]?.ToString() ?? "", p["price"]?.ToString() ?? "", ((bool?)p["active"] == true ? "Active" : "Inactive"), p["stock_quantity"]?.ToString() is { } count ? count + " units" : "—");
            products.Rows[index].Tag = p;
        }
        products.ClearSelection(); ClearProduct(); directories[products].RefreshRows();
    }
    private void ClearProduct()
    {
        productId = null; name.Clear(); productNumber.Clear(); detail.Clear(); price.Clear(); originalPrice.Clear(); stock.Clear();
        ResetProductImage(); productCategory.SelectedIndex = 0; active.Checked = false;
    }
    private void SelectProduct()
    {
        if (products.SelectedRows.Count != 1 || products.SelectedRows[0].Tag is not JsonObject p) return;
        productId = Guid.Parse(p["id"]!.ToString()); name.Text = p["name"]?.ToString(); productNumber.Text = p["product_number"]?.ToString(); detail.Text = p["detail"]?.ToString();
        price.Text = p["price"]?.ToString(); originalPrice.Text = p["original_price"]?.ToString(); stock.Text = p["stock_quantity"]?.ToString();
        var selectedCategory = p["category_id"]?.ToString();
        productCategory.SelectedIndex = Math.Max(0, productCategory.Items.Cast<CategoryChoice>().ToList().FindIndex(c => c.Id == selectedCategory));
        active.Checked = (bool?)p["active"] ?? false;
        ResetProductImage(); productImageUrl = p["image_url"]?.ToString();
        if (string.IsNullOrWhiteSpace(productImageUrl)) return;
        productImageInfo.Text = "Existing product image";
        if (Uri.TryCreate(productImageUrl, UriKind.Absolute, out var image) && image.Scheme is "https" or "http")
        {
            var source = new CancellationTokenSource(); editorPreviews[productPreview] = source;
            _ = LoadEditorPreview(productPreview, image.ToString(), false, source.Token);
        }
        else productImageInfo.Text = "Existing image (preview unavailable)";
    }
    private void ResetProductImage()
    {
        if (editorPreviews.Remove(productPreview, out var old)) { old.Cancel(); old.Dispose(); }
        productPreview.Image?.Dispose(); productPreview.Image = null;
        selectedProductImage = null; uploadedProductImageUrl = null; productImageUrl = null; productImageInfo.Text = "No image selected";
    }
    private async Task ChooseProductImage()
    {
        using var dialog = new OpenFileDialog { Filter = "Images|*.jpg;*.jpeg;*.png;*.webp", Title = "Choose product image" };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        productBusy = true; tabs.Enabled = false;
        try
        {
            var image = await ProductImage.ReadAsync(dialog.FileName);
            if (editorPreviews.Remove(productPreview, out var old)) { old.Cancel(); old.Dispose(); }
            using var stream = new MemoryStream(image.PreviewPng); using var decoded = Image.FromStream(stream);
            var preview = new Bitmap(decoded); productPreview.Image?.Dispose(); productPreview.Image = preview;
            selectedProductImage = image; uploadedProductImageUrl = null;
            productImageInfo.Text = $"{Path.GetFileName(dialog.FileName)}\n{image.Width} × {image.Height} px";
        }
        finally { productBusy = false; tabs.Enabled = client is not null; }
    }
    private async Task SaveProduct()
    {
        var input = ProductInput.Create(name.Text, productNumber.Text, detail.Text, price.Text, originalPrice.Text, stock.Text,
            productImageUrl, (productCategory.SelectedItem as CategoryChoice)?.Id, active.Checked);
        productBusy = true; tabs.Enabled = false;
        try
        {
            if (selectedProductImage is not null)
            {
                uploadedProductImageUrl ??= await client!.UploadProductImage(selectedProductImage);
                input = input with { ImageUrl = uploadedProductImageUrl };
            }
            await ProductService.Save(client!, productId, input);
            await LoadProducts();
        }
        finally { productBusy = false; tabs.Enabled = client is not null; }
    }
    private async Task DeleteProduct()
    {
        if (!productId.HasValue) throw new InvalidOperationException("Select a product first.");
        if (MessageBox.Show(this, "Delete this product?", "Confirm", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        var result = await client!.Request($"/rest/v1/products?id=eq.{productId}", HttpMethod.Delete, returnRepresentation: true) as JsonArray;
        if (result?.Count != 1) throw new InvalidOperationException("Product was not deleted. Refresh and try again.");
        await LoadProducts();
    }
    private TabPage CategoriesTab()
    {
        var tab = new TabPage("Categories");
        var split = new SplitContainer { Dock = DockStyle.Fill, Width = 1100, SplitterDistance = 650 };
        var controls = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true };
        controls.Controls.Add(Button("Refresh", async (_, _) => await Run(LoadCategories)));
        controls.Controls.Add(Button("New category", (_, _) => { categories.ClearSelection(); ClearCategory(); }));
        var directory = new DirectoryPanel("Category Directory", categories, controls, c => (bool?)c["active"] == true ? "Visible" : "Hidden");
        directories[categories] = directory;
        AddRowActions(categories, DeleteCategory);
        AddThumbnails(categories, directory, "categories");
        AddReordering(categories, "categories", LoadCategories);
        var edit = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true, Padding = new Padding(12) , Tag = "card" };
        edit.Controls.Add(new Label { Text = "Edit Category Details", AutoSize = true, Font = new Font("Segoe UI", 14F, FontStyle.Bold), Margin = new Padding(3, 4, 3, 16) });
        Field(edit, "Name", categoryName); Field(edit, "Display order (lowest first)", categoryOrder); Field(edit, "Image (optional)", categoryImage); edit.Controls.Add(categoryPreview);
        edit.Controls.Add(Button("Choose image", (_, _) => {
            using var dialog = new OpenFileDialog { Filter = "Images|*.jpg;*.jpeg;*.png;*.webp", Title = "Choose category image" };
            if (dialog.ShowDialog(this) == DialogResult.OK) { selectedCategoryFile = dialog.FileName; categoryImage.Text = Path.GetFileName(dialog.FileName); SetEditorPreview(categoryPreview, "categories", selectedCategoryFile, true); }
        }));
        edit.Controls.Add(Button("Remove image", (_, _) => { selectedCategoryFile = null; categoryImagePath = null; categoryImage.Clear(); SetEditorPreview(categoryPreview, "categories", null); }));
        edit.Controls.Add(new Label { Text = "JPG, PNG or WebP, up to 10 MB.", Width = 300, Height = 35 });
        edit.Controls.Add(categoryActive);
        edit.Controls.Add(Button("Save category", async (_, _) => await Run(SaveCategory)));
        edit.Controls.Add(Button("Delete category", async (_, _) => await Run(DeleteCategory)));
        categories.SelectionChanged += (_, _) => SelectCategory();
        split.Panel1.Controls.Add(directory); split.Panel2.Controls.Add(edit); tab.Controls.Add(split); return tab;
    }
    private async Task LoadCategories()
    {
        var rows = await client!.GetAll("categories", "select=*&order=sort_order.asc,name.asc,id.asc");
        ClearThumbnails(categories); categories.Rows.Clear(); productCategory.Items.Clear(); productCategory.Items.Add(new CategoryChoice("No category", null));
        foreach (var category in rows)
        {
            int index = categories.Rows.Add(category["name"]?.ToString() ?? "", category["sort_order"]?.ToString() ?? "", ((bool?)category["active"] == true ? "Visible" : "Hidden"));
            categories.Rows[index].Tag = category;
            productCategory.Items.Add(new CategoryChoice(category["name"]?.ToString() ?? "", category["id"]?.ToString()));
        }
        productCategory.SelectedIndex = 0; categories.ClearSelection(); ClearCategory(); directories[categories].RefreshRows();
    }
    private void ClearCategory()
    {
        categoryId = null; categoryImagePath = null; selectedCategoryFile = null;
        categoryName.Clear(); categoryOrder.Text = "0"; categoryImage.Clear(); categoryActive.Checked = false; SetEditorPreview(categoryPreview, "categories", null);
    }
    private void SelectCategory()
    {
        if (categories.SelectedRows.Count != 1 || categories.SelectedRows[0].Tag is not JsonObject category) return;
        categoryId = Guid.Parse(category["id"]!.ToString()); categoryName.Text = category["name"]?.ToString();
        categoryOrder.Text = category["sort_order"]?.ToString(); categoryImagePath = category["image_path"]?.ToString();
        categoryImage.Text = categoryImagePath; selectedCategoryFile = null; categoryActive.Checked = (bool?)category["active"] ?? false;
        SetEditorPreview(categoryPreview, "categories", categoryImagePath);
    }
    private async Task SaveCategory()
    {
        var title = categoryName.Text.Trim();
        if (title.Length is < 1 or > 150) throw new ArgumentException("Name must contain 1–150 characters.");
        if (!int.TryParse(categoryOrder.Text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var order)) throw new ArgumentException("Enter a whole number for display order.");
        tabs.Enabled = false;
        try
        {
            if (selectedCategoryFile is not null)
            {
                categoryImagePath = await client!.UploadCategory(selectedCategoryFile);
                selectedCategoryFile = null; categoryImage.Text = categoryImagePath;
            }
            var payload = new { name = title, image_path = categoryImagePath, sort_order = order, active = categoryActive.Checked };
            var result = await client!.Request(categoryId.HasValue ? $"/rest/v1/categories?id=eq.{categoryId}" : "/rest/v1/categories", categoryId.HasValue ? HttpMethod.Patch : HttpMethod.Post, payload, true) as JsonArray;
            if (result?.Count != 1) throw new InvalidOperationException("Category was not saved. Refresh and try again.");
            await LoadCategories(); await LoadProducts();
        }
        finally { tabs.Enabled = true; }
    }
    private async Task DeleteCategory()
    {
        if (!categoryId.HasValue) throw new InvalidOperationException("Select a category first.");
        if (MessageBox.Show(this, "Delete this category? Its products will become uncategorized.", "Confirm", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        var result = await client!.Request($"/rest/v1/categories?id=eq.{categoryId}", HttpMethod.Delete, returnRepresentation: true) as JsonArray;
        if (result?.Count != 1) throw new InvalidOperationException("Category was not deleted. Refresh and try again.");
        await LoadCategories(); await LoadProducts();
    }

    private TabPage SlidesTab()
    {
        var tab = new TabPage("Slides");
        var split = new SplitContainer { Dock = DockStyle.Fill, Width = 1100, SplitterDistance = 650 };
        var controls = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true };
        controls.Controls.Add(Button("Refresh", async (_, _) => await Run(async () => { await LoadSlides(); await LoadSlideSettings(); })));
        controls.Controls.Add(Button("New slide", (_, _) => { slides.ClearSelection(); ClearSlide(); }));
        controls.Controls.Add(slideAutoplay);
        controls.Controls.Add(new Label { Text = "Seconds per slide", AutoSize = true, Padding = new Padding(0, 7, 0, 0) });
        controls.Controls.Add(slideInterval);
        controls.Controls.Add(saveSlideSettings);
        saveSlideSettings.Click += async (_, _) => await Run(SaveSlideSettings);
        var directory = new DirectoryPanel("Homepage Slides", slides, controls, s => (bool?)s["active"] == true ? "Visible" : "Hidden");
        directories[slides] = directory;
        AddRowActions(slides, DeleteSlide);
        AddThumbnails(slides, directory, "slides");
        AddReordering(slides, "slides", LoadSlides);
        var edit = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true, Padding = new Padding(12) , Tag = "card" };
        edit.Controls.Add(new Label { Text = "Edit Slide Details", AutoSize = true, Font = new Font("Segoe UI", 14F, FontStyle.Bold), Margin = new Padding(3, 4, 3, 16) });
        Field(edit, "Title / image description", slideTitle);
        Field(edit, "Link URL (optional)", slideLink);
        Field(edit, "Display order (lowest first)", slideOrder);
        Field(edit, "Image", slideImage); edit.Controls.Add(slidePreview);
        edit.Controls.Add(Button("Choose image", (_, _) => {
            using var dialog = new OpenFileDialog { Filter = "Images|*.jpg;*.jpeg;*.png;*.webp", Title = "Choose slide image" };
            if (dialog.ShowDialog(this) == DialogResult.OK) { selectedSlideFile = dialog.FileName; slideImage.Text = Path.GetFileName(dialog.FileName); SetEditorPreview(slidePreview, "slides", selectedSlideFile, true); }
        }));
        edit.Controls.Add(Button("Remove image", (_, _) => { selectedSlideFile = null; slideImagePath = null; slideImage.Clear(); SetEditorPreview(slidePreview, "slides", null); }));
        edit.Controls.Add(new Label { Text = "JPG, PNG or WebP, up to 10 MB. The whole image is shown.", Width = 300, Height = 40 });
        edit.Controls.Add(slideActive);
        edit.Controls.Add(Button("Save slide", async (_, _) => await Run(SaveSlide)));
        edit.Controls.Add(Button("Delete slide", async (_, _) => await Run(DeleteSlide)));
        slides.SelectionChanged += (_, _) => SelectSlide();
        split.Panel1.Controls.Add(directory); split.Panel2.Controls.Add(edit); tab.Controls.Add(split); return tab;
    }
    private async Task LoadSlides()
    {
        var rows = await client!.GetAll("slides", "select=*&order=sort_order.asc,id.asc");
        ClearThumbnails(slides); slides.Rows.Clear();
        foreach (var slide in rows)
        {
            int index = slides.Rows.Add(slide["title"]?.ToString() ?? "", slide["sort_order"]?.ToString() ?? "", ((bool?)slide["active"] == true ? "Visible" : "Hidden"));
            slides.Rows[index].Tag = slide;
        }
        slides.ClearSelection(); ClearSlide(); directories[slides].RefreshRows();
    }
    private async Task LoadSlideSettings()
    {
        slideAutoplay.Enabled = slideInterval.Enabled = saveSlideSettings.Enabled = false;
        var rows = await client!.GetAll("slideshow_settings", "select=autoplay_enabled,interval_seconds&id=eq.true");
        if (rows.Count != 1 || rows[0] is not JsonObject settings ||
            settings["autoplay_enabled"] is null || settings["interval_seconds"] is null)
            throw new InvalidOperationException("Slideshow settings are unavailable. Apply the slideshow settings migration.");
        var seconds = (int)settings["interval_seconds"]!;
        if (seconds < slideInterval.Minimum || seconds > slideInterval.Maximum)
            throw new InvalidOperationException("Slideshow interval is outside the supported range.");
        slideAutoplay.Checked = (bool)settings["autoplay_enabled"]!;
        slideInterval.Value = seconds;
        slideAutoplay.Enabled = slideInterval.Enabled = saveSlideSettings.Enabled = true;
    }
    private async Task SaveSlideSettings()
    {
        saveSlideSettings.Enabled = false;
        try
        {
            var payload = new { autoplay_enabled = slideAutoplay.Checked, interval_seconds = (int)slideInterval.Value };
            var result = await client!.Request("/rest/v1/slideshow_settings?id=eq.true", HttpMethod.Patch, payload, true) as JsonArray;
            if (result?.Count != 1) throw new InvalidOperationException("Slideshow settings were not saved. Refresh and try again.");
            await LoadSlideSettings();
        }
        finally { saveSlideSettings.Enabled = slideAutoplay.Enabled; }
    }
    private void ClearSlide()
    {
        slideId = null; slideImagePath = null; selectedSlideFile = null;
        slideTitle.Clear(); slideLink.Clear(); slideOrder.Text = "0"; slideImage.Clear(); slideActive.Checked = false; SetEditorPreview(slidePreview, "slides", null);
    }
    private void SelectSlide()
    {
        if (slides.SelectedRows.Count != 1 || slides.SelectedRows[0].Tag is not JsonObject slide) return;
        slideId = Guid.Parse(slide["id"]!.ToString()); slideTitle.Text = slide["title"]?.ToString();
        slideLink.Text = slide["link_url"]?.ToString(); slideOrder.Text = slide["sort_order"]?.ToString();
        slideImagePath = slide["image_path"]?.ToString(); slideImage.Text = slideImagePath;
        selectedSlideFile = null; slideActive.Checked = (bool?)slide["active"] ?? false;
        SetEditorPreview(slidePreview, "slides", slideImagePath);
    }
    private async Task SaveSlide()
    {
        var title = slideTitle.Text.Trim();
        if (title.Length is < 1 or > 150) throw new ArgumentException("Title must contain 1–150 characters.");
        if (!int.TryParse(slideOrder.Text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var order)) throw new ArgumentException("Enter a whole number for display order.");
        var link = slideLink.Text.Trim();
        if (link.Length > 2048 || (link.Length > 0 && (!Uri.TryCreate(link, UriKind.Absolute, out var uri) || (uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttp))))
            throw new ArgumentException("Enter a full http or https link, or leave it empty.");
        if (selectedSlideFile is null && slideImagePath is null) throw new ArgumentException("Choose an image first.");
        tabs.Enabled = false;
        try
        {
            if (selectedSlideFile is not null)
            {
                slideImagePath = await client!.UploadSlide(selectedSlideFile);
                selectedSlideFile = null; slideImage.Text = slideImagePath;
            }
            var payload = new { title, image_path = slideImagePath, link_url = link.Length == 0 ? null : link, sort_order = order, active = slideActive.Checked };
            var result = await client!.Request(slideId.HasValue ? $"/rest/v1/slides?id=eq.{slideId}" : "/rest/v1/slides", slideId.HasValue ? HttpMethod.Patch : HttpMethod.Post, payload, true) as JsonArray;
            if (result?.Count != 1) throw new InvalidOperationException("Slide was not saved. Refresh and try again.");
            await LoadSlides();
        }
        finally { tabs.Enabled = true; }
    }
    private async Task DeleteSlide()
    {
        if (!slideId.HasValue) throw new InvalidOperationException("Select a slide first.");
        if (MessageBox.Show(this, "Delete this slide?", "Confirm", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        var result = await client!.Request($"/rest/v1/slides?id=eq.{slideId}", HttpMethod.Delete, returnRepresentation: true) as JsonArray;
        if (result?.Count != 1) throw new InvalidOperationException("Slide was not deleted. Refresh and try again.");
        await LoadSlides();
    }

    private TabPage OrdersTab()
    {
        var tab = new TabPage("Orders");
        var split = new SplitContainer { Dock = DockStyle.Fill, Width = 1100, SplitterDistance = 650 };
        var search = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true };
        search.Controls.Add(orderSearch); search.Controls.Add(Button("Search", async (_, _) => await Run(LoadOrders)));
        search.Controls.Add(Button("Clear", async (_, _) => { orderSearch.Clear(); await Run(LoadOrders); }));
        search.Controls.Add(Button("Refresh orders", async (_, _) => await Run(LoadOrders)));
        var directory = new DirectoryPanel("Order Management", orders, search, o => o["status"]?.ToString(), 6);
        directories[orders] = directory;
        var right = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 2 };
        right.RowStyles.Add(new RowStyle(SizeType.AutoSize)); right.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        var actions = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, Tag = "card", Padding = new Padding(12) };
        actions.Controls.Add(new Label { Text = "ORDER DETAILS", AutoSize = true, Font = new Font("Segoe UI", 14F, FontStyle.Bold), Padding = new Padding(0, 4, 12, 0) });
        orderStatus.Items.AddRange(["new", "processing", "shipped", "completed", "cancelled"]);
        actions.Controls.Add(orderStatus); actions.Controls.Add(Button("Update status", async (_, _) => await Run(UpdateStatus)));
        actions.Controls.Add(Button("Copy reference", (_, _) =>
        {
            if (orders.SelectedRows.Count == 1 && orders.SelectedRows[0].Tag is JsonObject selected && selected["reference_id"] is JsonNode reference)
                Clipboard.SetText(reference.ToString());
        }));
        right.Controls.Add(actions, 0, 0); right.Controls.Add(orderDetail, 0, 1);
        orders.SelectionChanged += async (_, _) => await Run(ShowOrder);
        split.Panel1.Controls.Add(directory); split.Panel2.Controls.Add(right); tab.Controls.Add(split); return tab;
    }
    private async Task LoadOrders()
    {
        var query = "select=*&order=created_at.desc,id.asc";
        var search = orderSearch.Text.Trim();
        if (search.Length > 0)
        {
            if (search.Length == 11 && search.All(char.IsAsciiDigit)) query += "&reference_id=eq." + search;
            else if (Guid.TryParse(search, out var legacyId)) query += "&id=eq." + legacyId;
            else throw new ArgumentException("Enter an 11-digit reference or an old order UUID.");
        }
        var rows = await client!.GetAll("orders", query);
        orders.Rows.Clear();
        foreach (var order in rows)
        {
            int index = orders.Rows.Add(order["created_at"]?.ToString() ?? "", order["reference_id"]?.ToString() ?? "", order["customer"]?["fullName"]?.ToString() ?? "", order["total"]?.ToString() ?? "", order["status"]?.ToString() ?? "");
            orders.Rows[index].Tag = order;
        }
        orders.ClearSelection(); orderDetail.Clear(); orderStatus.SelectedIndex = -1; directories[orders].RefreshRows();
        await RefreshOrderAlert();
    }
    private async Task RefreshOrderAlert()
    {
        if (loadingOrderAlert || client is null) return;
        loadingOrderAlert = true; var source = client;
        try
        {
            var rows = await source.GetAll("orders", "select=id&status=eq.new&order=id.asc");
            if (!IsDisposed && ReferenceEquals(client, source)) { orderAlert.Text = $"New orders: {rows.Count}"; orderAlert.Enabled = rows.Count > 0; }
        }
        catch
        {
            if (!IsDisposed && ReferenceEquals(client, source)) { orderAlert.Text = "New orders: —"; orderAlert.Enabled = false; }
        }
        finally { loadingOrderAlert = false; }
    }
    private async Task ShowOrder()
    {
        if (orders.SelectedRows.Count != 1 || orders.SelectedRows[0].Tag is not JsonObject order) return;
        var id = Guid.Parse(order["id"]!.ToString());
        var status = order["status"]?.ToString() ?? "new";
        if (!orderStatus.Items.Contains(status)) orderStatus.Items.Add(status);
        orderStatus.SelectedItem = status;
        orderDetail.Text = "Loading…";
        var items = await client!.GetAll("order_items", $"select=*&order_id=eq.{id}&order=product_name.asc,product_id.asc");
        if (orders.SelectedRows.Count != 1 || orders.SelectedRows[0].Tag is not JsonObject selected || selected["id"]?.ToString() != id.ToString()) return;
        orderDetail.Text = OrderSummary.Format(order, items);
    }
    private async Task UpdateStatus()
    {
        if (orders.SelectedRows.Count != 1 || orders.SelectedRows[0].Tag is not JsonObject order || orderStatus.SelectedItem is null)
            throw new InvalidOperationException("Select an order and status first.");
        var id = Guid.Parse(order["id"]!.ToString());
        var result = await client!.Request($"/rest/v1/orders?id=eq.{id}", HttpMethod.Patch, new { status = orderStatus.SelectedItem.ToString() }, true) as JsonArray;
        if (result?.Count != 1) throw new InvalidOperationException("Status was not updated. Refresh and try again.");
        await LoadOrders();
    }

    private TabPage PageContentTab()
    {
        var split = new SplitContainer { Dock = DockStyle.Fill, Width = 1100, SplitterDistance = 650 };
        var controls = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true };
        contentPage.Items.AddRange(["about", "contact"]); contentPage.SelectedIndex = 0;
        controls.Controls.Add(new Label { Text = "Page", AutoSize = true, Padding = new Padding(0, 7, 0, 0) });
        controls.Controls.Add(contentPage);
        controls.Controls.Add(Button("Refresh", async (_, _) => await Run(LoadPageContent)));
        controls.Controls.Add(Button("New text", (_, _) => { if (!contentBusy) { contentRows.ClearSelection(); ClearPageContent(); } }));
        contentPage.SelectedIndexChanged += async (_, _) => { if (changingContentPage) return; contentLoaded = false; if (client is not null) await Run(LoadPageContent); };
        var directory = new DirectoryPanel("Content Sections Directory", contentRows, controls, c => c["kind"]?.ToString());
        directories[contentRows] = directory;
        AddRowActions(contentRows, DeletePageContent);
        AddReordering(contentRows, "page_content", LoadPageContent, () => contentPage.SelectedItem?.ToString());
        contentKind.Items.AddRange(["intro", "section", "faq"]); contentKind.SelectedIndex = 0;
        contentEdit.Tag = "card";
        contentEdit.Controls.Add(new Label { Text = "Edit Content Element", AutoSize = true, Font = new Font("Segoe UI", 14F, FontStyle.Bold) });
        Field(contentEdit, "Type (intro, section or FAQ)", contentKind);
        Field(contentEdit, "Heading", contentTitle);
        Field(contentEdit, "Text", contentBody);
        Field(contentEdit, "Display order (lowest first)", contentOrder);
        contentEdit.Controls.Add(new Label { Text = "Plain text only. Changes appear on the website after refresh.", Width = 300, Height = 50 });
        contentEdit.Controls.Add(Button("Save text", async (_, _) => await Run(SavePageContent)));
        contentEdit.Controls.Add(Button("Delete text", async (_, _) => await Run(DeletePageContent)));
        contentRows.SelectionChanged += (_, _) => SelectPageContent();
        split.Panel1.Controls.Add(directory); split.Panel2.Controls.Add(contentEdit); contentTab.Controls.Add(split);
        ClearPageContent();
        return contentTab;
    }
    private void ClearPageContent()
    {
        contentId = null; contentTitle.Clear(); contentBody.Clear(); contentOrder.Text = "0"; contentKind.SelectedIndex = 0;
    }
    private async Task LoadPageContent()
    {
        if (contentBusy) return;
        contentBusy = true; contentLoaded = false; contentPage.Enabled = contentRows.Enabled = contentEdit.Enabled = false;
        contentRows.Rows.Clear(); ClearPageContent();
        try
        {
            var page = contentPage.SelectedItem?.ToString() ?? throw new InvalidOperationException("Choose a page.");
            var rows = await PageContentService.Load(client!, page);
            foreach (var item in rows)
            {
                int index = contentRows.Rows.Add(item["title"]?.ToString() ?? "", item["kind"]?.ToString() ?? "", item["sort_order"]?.ToString() ?? "");
                contentRows.Rows[index].Tag = item;
            }
            contentRows.ClearSelection(); ClearPageContent(); contentLoaded = true; directories[contentRows].RefreshRows();
        }
        finally { contentBusy = false; contentPage.Enabled = contentRows.Enabled = contentEdit.Enabled = true; }
    }
    private void SelectPageContent()
    {
        if (contentBusy || contentRows.SelectedRows.Count != 1 || contentRows.SelectedRows[0].Tag is not JsonObject item) return;
        contentId = Guid.Parse(item["id"]!.ToString());
        contentTitle.Text = item["title"]?.ToString(); contentBody.Text = item["body"]?.ToString();
        contentOrder.Text = item["sort_order"]?.ToString(); contentKind.SelectedItem = item["kind"]?.ToString();
    }
    private async Task SavePageContent()
    {
        var page = contentPage.SelectedItem?.ToString() ?? throw new InvalidOperationException("Choose a page.");
        var kind = contentKind.SelectedItem?.ToString() ?? throw new InvalidOperationException("Choose a text type.");
        tabs.Enabled = false;
        try
        {
            await PageContentService.Save(client!, contentId, page, kind, contentTitle.Text, contentBody.Text, contentOrder.Text);
            await LoadPageContent();
        }
        finally { tabs.Enabled = true; }
    }
    private async Task DeletePageContent()
    {
        if (!contentId.HasValue) throw new InvalidOperationException("Select text first.");
        if (MessageBox.Show(this, "Delete this text?", "Confirm", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        var page = contentPage.SelectedItem?.ToString() ?? throw new InvalidOperationException("Choose a page.");
        tabs.Enabled = false;
        try
        {
            await PageContentService.Delete(client!, contentId.Value, page);
            await LoadPageContent();
        }
        finally { tabs.Enabled = true; }
    }

    private TabPage ContactMethodsTab()
    {
        var split = new SplitContainer { Dock = DockStyle.Fill, Width = 1100, SplitterDistance = 650 };
        var controls = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true };
        controls.Controls.Add(Button("Refresh", async (_, _) => await Run(LoadContactMethods)));
        controls.Controls.Add(Button("New contact method", (_, _) => { if (!methodsBusy) { methodRows.ClearSelection(); ClearContactMethod(); } }));
        var directory = new DirectoryPanel("Contact Methods", methodRows, controls, m => m["kind"]?.ToString());
        directories[methodRows] = directory;
        AddRowActions(methodRows, DeleteContactMethod);
        AddReordering(methodRows, "contact_methods", LoadContactMethods);
        methodKind.Items.AddRange(["whatsapp", "instagram", "email", "other"]); methodKind.SelectedIndex = 0;
        methodEdit.Tag = "card";
        methodEdit.Controls.Add(new Label { Text = "Edit Contact Method", AutoSize = true, Font = new Font("Segoe UI", 14F, FontStyle.Bold) });
        Field(methodEdit, "Icon type", methodKind); Field(methodEdit, "Heading (max 100)", methodTitle);
        Field(methodEdit, "Description (max 300)", methodDescription); Field(methodEdit, "Contact detail (max 150)", methodValue);
        Field(methodEdit, "Badge (optional, max 60)", methodBadge); Field(methodEdit, "Note (optional, max 200)", methodNote);
        Field(methodEdit, "Button label (max 60)", methodAction); Field(methodEdit, "HTTPS link or mailto: address", methodUrl);
        Field(methodEdit, "Display order (lowest first)", methodOrder); methodEdit.Controls.Add(methodActive);
        methodEdit.Controls.Add(new Label { Text = "For WhatsApp, use https://wa.me/ followed by the full number. For email, use mailto: followed by the address.", Width = 300, Height = 75 });
        methodEdit.Controls.Add(Button("Save contact method", async (_, _) => await Run(SaveContactMethod)));
        methodEdit.Controls.Add(Button("Delete contact method", async (_, _) => await Run(DeleteContactMethod)));
        methodRows.SelectionChanged += (_, _) => SelectContactMethod();
        split.Panel1.Controls.Add(directory); split.Panel2.Controls.Add(methodEdit); methodsTab.Controls.Add(split);
        ClearContactMethod(); return methodsTab;
    }
    private void ClearContactMethod()
    {
        methodId = null; methodTitle.Clear(); methodDescription.Clear(); methodValue.Clear(); methodBadge.Clear(); methodNote.Clear(); methodAction.Clear(); methodUrl.Clear(); methodOrder.Text = "0"; methodKind.SelectedIndex = 0; methodActive.Checked = false;
    }
    private async Task LoadContactMethods()
    {
        if (methodsBusy) return;
        methodsBusy = true; methodsLoaded = false; methodRows.Enabled = methodEdit.Enabled = false;
        methodRows.Rows.Clear(); ClearContactMethod();
        try
        {
            var rows = await ContactMethodService.Load(client!);
            foreach (var item in rows)
            {
                int index = methodRows.Rows.Add(item["title"]?.ToString() ?? "", item["kind"]?.ToString() ?? "", item["sort_order"]?.ToString() ?? "", ((bool?)item["active"] == true ? "Visible" : "Hidden"));
                methodRows.Rows[index].Tag = item;
            }
            methodRows.ClearSelection(); ClearContactMethod(); methodsLoaded = true; directories[methodRows].RefreshRows();
        }
        finally { methodsBusy = false; methodRows.Enabled = methodEdit.Enabled = true; }
    }
    private void SelectContactMethod()
    {
        if (methodsBusy || methodRows.SelectedRows.Count != 1 || methodRows.SelectedRows[0].Tag is not JsonObject item) return;
        methodId = Guid.Parse(item["id"]!.ToString()); methodKind.SelectedItem = item["kind"]?.ToString();
        methodTitle.Text = item["title"]?.ToString(); methodDescription.Text = item["description"]?.ToString(); methodValue.Text = item["contact_value"]?.ToString();
        methodBadge.Text = item["badge"]?.ToString(); methodNote.Text = item["note"]?.ToString(); methodAction.Text = item["action_label"]?.ToString();
        methodUrl.Text = item["link_url"]?.ToString(); methodOrder.Text = item["sort_order"]?.ToString(); methodActive.Checked = (bool?)item["active"] ?? false;
    }
    private async Task SaveContactMethod()
    {
        var kind = methodKind.SelectedItem?.ToString() ?? throw new InvalidOperationException("Choose a contact type.");
        var input = new ContactMethodInput(kind, methodTitle.Text, methodDescription.Text, methodValue.Text, methodBadge.Text, methodNote.Text, methodAction.Text, methodUrl.Text, methodOrder.Text, methodActive.Checked);
        tabs.Enabled = false;
        try { await ContactMethodService.Save(client!, methodId, input); await LoadContactMethods(); }
        finally { tabs.Enabled = true; }
    }
    private async Task DeleteContactMethod()
    {
        if (!methodId.HasValue) throw new InvalidOperationException("Select a contact method first.");
        if (MessageBox.Show(this, "Delete this contact method?", "Confirm", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        tabs.Enabled = false;
        try { await ContactMethodService.Delete(client!, methodId.Value); await LoadContactMethods(); }
        finally { tabs.Enabled = true; }
    }

    private TabPage WebsiteTab()
    {
        var tab = new TabPage("Website files") { Padding = new Padding(24, 20, 24, 20) };
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3 };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 88)); layout.RowStyles.Add(new RowStyle(SizeType.AutoSize)); layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        var heading = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false };
        heading.Controls.Add(new Label { Text = "NUTRINSPORTS   /   WEBSITE FILES", AutoSize = true, Font = new Font("Segoe UI", 9F, FontStyle.Bold), Tag = "accent", Margin = new Padding(2, 2, 2, 4) });
        heading.Controls.Add(new Label { Text = "Website files", AutoSize = true, Font = new Font("Segoe UI", 20F, FontStyle.Bold), Margin = Padding.Empty });
        heading.Controls.Add(new Label { Text = "Edit the website files on this computer.", AutoSize = true, Tag = "muted", Font = new Font("Segoe UI", 9F), Margin = new Padding(2, 2, 2, 0) });
        layout.Controls.Add(heading, 0, 0);
        var toolbarCard = new ProductCardPanel { Dock = DockStyle.Top, AutoSize = true, Margin = new Padding(0, 0, 0, 14) };
        var toolbar = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 2, Padding = new Padding(14, 10, 14, 10), Tag = "card" };
        toolbar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100)); toolbar.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        toolbar.Controls.Add(new Label { Text = "WEBSITE FOLDER", AutoSize = true, Font = new Font("Segoe UI", 9F, FontStyle.Bold), Tag = "muted", Margin = new Padding(3, 0, 3, 5) }, 0, 0);
        folder.Dock = DockStyle.Fill; folder.AccessibleName = "Website folder"; toolbar.Controls.Add(folder, 0, 1);
        var folderActions = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Tag = "card", Anchor = AnchorStyles.Right };
        folderActions.Controls.Add(Button("Choose folder", (_, _) => ChooseFolder()));
        folderActions.Controls.Add(Button("Open folder", (_, _) => { if (Directory.Exists(folder.Text)) System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(folder.Text) { UseShellExecute = true }); }));
        toolbar.Controls.Add(folderActions, 1, 1);
        var localNote = new Label { Text = "Save changes locally, then deploy through your hosting provider.", AutoSize = true, Tag = "muted", Margin = new Padding(3, 7, 3, 0) };
        toolbar.Controls.Add(localNote, 0, 2); toolbar.SetColumnSpan(localNote, 2); toolbarCard.Controls.Add(toolbar); layout.Controls.Add(toolbarCard, 0, 1);

        file.Items.AddRange(SiteFiles);
        file.SelectedIndexChanged += (_, _) => { OpenFile(); SyncWebsiteTree(); };
        websiteFiles.AfterSelect += (_, e) => { if (!changingTree && e.Node?.Tag is string selected) { file.SelectedItem = selected; SyncWebsiteTree(); } };
        editor.TextChanged += (_, _) => { if (!changingFile) { websiteDocument?.Update(editor.Text); editorDirty = true; } UpdateWebsiteStatus(); };
        var split = new SplitContainer { Dock = DockStyle.Fill, Width = 1100, SplitterDistance = 245, SplitterWidth = 16, FixedPanel = FixedPanel.Panel1 };
        var treePanel = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 3, Padding = new Padding(14), Tag = "card" };
        treePanel.RowStyles.Add(new RowStyle(SizeType.AutoSize)); treePanel.RowStyles.Add(new RowStyle(SizeType.AutoSize)); treePanel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        treePanel.Controls.Add(new Label { Text = "FILES & ASSETS", AutoSize = true, Font = new Font("Segoe UI", 9F, FontStyle.Bold), Tag = "accent", Margin = new Padding(3, 2, 3, 6) }, 0, 0);
        treePanel.Controls.Add(new Label { Text = "Website files", AutoSize = true, Font = new Font("Segoe UI", 13F, FontStyle.Bold), Margin = new Padding(3, 0, 3, 10) }, 0, 1);
        treePanel.Controls.Add(websiteFiles, 0, 2);
        var treeCard = new ProductCardPanel(); treeCard.Controls.Add(treePanel); split.Panel1.Controls.Add(treeCard);
        var editorPanel = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, Padding = new Padding(14), Tag = "card" };
        editorPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize)); editorPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 100)); editorPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        var editorHeader = new TableLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, ColumnCount = 3, Padding = new Padding(0, 0, 0, 10), Tag = "card" };
        editorHeader.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100)); editorHeader.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 210)); editorHeader.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        editorHeader.Controls.Add(websiteCurrentFile, 0, 0); file.Dock = DockStyle.Fill; file.AccessibleName = "Select website file"; editorHeader.Controls.Add(file, 1, 0);
        editorHeader.Controls.Add(Button("Save file", (_, _) => SaveFile()), 2, 0);
        editorPanel.Controls.Add(editorHeader, 0, 0); editorPanel.Controls.Add(editor, 0, 1);
        websiteSaveStatus.Margin = new Padding(3, 10, 3, 0); editorPanel.Controls.Add(websiteSaveStatus, 0, 2);
        var editorCard = new ProductCardPanel(); editorCard.Controls.Add(editorPanel); split.Panel2.Controls.Add(editorCard);
        layout.Controls.Add(split, 0, 2); tab.Controls.Add(layout); return tab;
    }
    private void UpdateWebsiteStatus()
    {
        websiteCurrentFile.Text = currentFile ?? "No file selected";
        websiteSaveStatus.Text = currentFile is null ? "Choose a website folder and file." : editorDirty ? "Unsaved changes" : "File saved locally";
    }
    private bool ConfirmDiscard() => MessageBox.Show(this, "Discard unsaved website file changes?", "Unsaved changes", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;
    private void ChooseFolder()
    {
        if (editorDirty && !ConfirmDiscard()) return;
        using var dialog = new FolderBrowserDialog { Description = "Choose the website repository folder" };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        if (!File.Exists(Path.Combine(dialog.SelectedPath, "index.html")) || !File.Exists(Path.Combine(dialog.SelectedPath, "catalog.js")))
        { MessageBox.Show(this, "Choose the folder containing index.html and catalog.js."); return; }
        folder.Text = dialog.SelectedPath; currentFile = null; websiteDocument = null; editorDirty = false; UpdateWebsiteStatus();
        ReloadWebsiteTree();
        if (file.SelectedIndex == -1) file.SelectedIndex = 0; else OpenFile();
    }
    private void ReloadWebsiteTree()
    {
        changingTree = true;
        websiteFiles.Nodes.Clear();
        foreach (var name in SiteFiles.Where(name => File.Exists(Path.Combine(folder.Text, name))))
            websiteFiles.Nodes.Add(new TreeNode(name) { Tag = name });
        changingTree = false;
    }
    private void SyncWebsiteTree()
    {
        changingTree = true;
        websiteFiles.SelectedNode = websiteFiles.Nodes.Cast<TreeNode>().FirstOrDefault(node => string.Equals(node.Tag as string, currentFile, StringComparison.Ordinal));
        changingTree = false;
    }
    private void OpenFile()
    {
        if (changingFile || string.IsNullOrEmpty(folder.Text) || file.SelectedItem is not string selected) return;
        if (editorDirty && !ConfirmDiscard())
        {
            changingFile = true; file.SelectedItem = currentFile; changingFile = false; return;
        }
        try
        {
            var content = File.ReadAllText(Path.Combine(folder.Text, selected));
            var document = new WebsiteTextDocument(content);
            changingFile = true; editor.Text = document.DisplayText; changingFile = false;
            websiteDocument = document; currentFile = selected; editorDirty = false; UpdateWebsiteStatus();
        }
        catch (Exception ex)
        {
            changingFile = true; file.SelectedItem = currentFile; changingFile = false;
            MessageBox.Show(this, ex.Message, "Could not open file");
        }
    }
    private void SaveFile()
    {
        if (currentFile is null || string.IsNullOrEmpty(folder.Text)) { MessageBox.Show(this, "Choose a website folder and file first."); return; }
        try { File.WriteAllText(Path.Combine(folder.Text, currentFile), websiteDocument?.GetText(editor.Text) ?? editor.Text, new UTF8Encoding(false)); editorDirty = false; UpdateWebsiteStatus(); notice.Text = "File saved locally. Deploy to publish."; }
        catch (Exception ex) { MessageBox.Show(this, ex.Message, "Could not save file"); }
    }
}
