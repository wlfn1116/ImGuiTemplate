using System.Numerics;
using System.Text;
using Hexa.NET.ImGui;

namespace ImGuiTemplate;

/// <summary>
/// The application layer — everything drawn each frame hangs off <see cref="Render"/>.
///
/// This is the blank starting point: a full-window dockspace so panels can be docked
/// anywhere, a menu bar, one example panel showing a handful of styled widgets, and a
/// toggle for Dear ImGui's built-in demo window (the best live reference there is for
/// every widget the library offers). Delete the example, keep the shell, build your app.
///
/// Panels are docked into the dockspace by default, so the app reads as a single native
/// window rather than a floating ImGui window sitting inside the OS window.
/// </summary>
public sealed unsafe class App
{
    /// <summary>Window / application title, shared with the SDL window in <see cref="Program"/>.</summary>
    public const string Title = "ImGui Template";

    private bool _showDemoWindow;
    private bool _showExamplePanel = true;

    // Example widget state — here only to give the example window something to drive.
    private readonly byte[] _textBuffer = new byte[256];
    private float _sliderValue = 0.42f;
    private Vector3 _accent = new(0.26f, 0.59f, 0.98f);
    private int _counter;

    /// <summary>Draw one frame of UI. <paramref name="running"/> is set false to quit (File &gt; Exit).</summary>
    public void Render(ref bool running)
    {
        uint dockId = DrawDockSpaceHost(ref running);

        if (_showExamplePanel) DrawExamplePanel(dockId);
        if (_showDemoWindow) ImGui.ShowDemoWindow(ref _showDemoWindow);
    }

    /// <summary>
    /// A full-viewport host window carrying the menu bar and the dockspace, and the only real
    /// window the user sees: it has no decoration of its own, so it reads as the client area of
    /// the OS window. Panels dock into it (or float over it); an empty central node is left
    /// transparent so the app background shows through. Returns the dockspace id, which panels
    /// pass to <see cref="ImGui.SetNextWindowDockID(uint, ImGuiCond)"/> to dock themselves.
    /// </summary>
    private uint DrawDockSpaceHost(ref bool running)
    {
        var vp = ImGui.GetMainViewport();
        ImGui.SetNextWindowPos(vp.WorkPos);
        ImGui.SetNextWindowSize(vp.WorkSize);

        // NoBackground pairs with PassthruCentralNode below: without it the host's own background
        // would paint over the window behind, and "passthru" would have nothing to show through to.
        const ImGuiWindowFlags flags =
            ImGuiWindowFlags.NoTitleBar | ImGuiWindowFlags.NoCollapse |
            ImGuiWindowFlags.NoResize | ImGuiWindowFlags.NoMove |
            ImGuiWindowFlags.NoBringToFrontOnFocus | ImGuiWindowFlags.NoNavFocus |
            ImGuiWindowFlags.NoDocking | ImGuiWindowFlags.NoBackground |
            ImGuiWindowFlags.MenuBar;

        ImGui.PushStyleVar(ImGuiStyleVar.WindowRounding, 0f);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowBorderSize, 0f);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, Vector2.Zero);
        ImGui.Begin("##DockSpaceHost", flags);
        ImGui.PopStyleVar(3);

        if (ImGui.BeginMenuBar())
        {
            if (ImGui.BeginMenu("File"))
            {
                if (ImGui.MenuItem("Exit", "Alt+F4")) running = false;
                ImGui.EndMenu();
            }
            if (ImGui.BeginMenu("View"))
            {
                ImGui.MenuItem("Example Panel", "", ref _showExamplePanel);
                ImGui.MenuItem("Dear ImGui Demo", "", ref _showDemoWindow);
                ImGui.EndMenu();
            }
            ImGui.EndMenuBar();
        }

        uint dockId = ImGui.GetID("##DockSpace");
        ImGui.DockSpace(dockId, Vector2.Zero, ImGuiDockNodeFlags.PassthruCentralNode);

        ImGui.End();
        return dockId;
    }

    /// <summary>
    /// A sampler panel — replace its body with your own UI. It docks itself into the dockspace on
    /// first use, so it fills the window instead of floating inside it; drag its tab to split the
    /// dockspace or tear the panel off into a floating window.
    /// </summary>
    private void DrawExamplePanel(uint dockId)
    {
        ImGui.SetNextWindowDockID(dockId, ImGuiCond.FirstUseEver);
        ImGui.SetNextWindowSize(new Vector2(440, 320), ImGuiCond.FirstUseEver);
        if (ImGui.Begin("Example", ref _showExamplePanel))
        {
            ImGui.TextWrapped("Welcome to your Dear ImGui template. Edit App.cs to build your UI; "
                + "drag this panel's tab to split the dockspace or tear it off into its own window.");
            ImGui.Spacing();

            ImGui.SeparatorText("Widgets");
            // Docked, this panel is as wide as the window; without a cap, ImGui would stretch every
            // input to ~65% of that. Widths are best expressed in ems so they track the font size.
            ImGui.PushItemWidth(ImGui.GetFontSize() * 20f);
            InputText("Text", _textBuffer);
            ImGui.SliderFloat("Slider", ref _sliderValue, 0f, 1f);
            ImGui.ColorEdit3("Accent", ref _accent);
            ImGui.PopItemWidth();

            if (ImGui.Button("Click me")) _counter++;
            ImGui.SameLine();
            ImGui.Text($"count = {_counter}");

            ImGui.Spacing();
            ImGui.SeparatorText("Reference");
            ImGui.Checkbox("Show Dear ImGui demo window", ref _showDemoWindow);

            var io = ImGui.GetIO();
            ImGui.Spacing();
            ImGui.Text($"{io.Framerate:0.0} FPS  ({1000f / io.Framerate:0.00} ms/frame)");
        }
        ImGui.End();
    }

    /// <summary>
    /// One house style for every window: a compact dark theme with rounded shells and frames.
    /// Called once at startup — tweak here to reskin the whole app at a stroke. Note that
    /// <see cref="ImGui.StyleColorsDark()"/> resets the full style, so it must come first.
    /// </summary>
    public static void ApplyGlobalStyle()
    {
        ImGui.StyleColorsDark();

        var st = ImGui.GetStyle();
        st.WindowRounding = 8f;
        st.WindowBorderSize = 1f;
        st.PopupRounding = 7f;
        st.FrameRounding = 4f;
        st.GrabRounding = 3f;
        st.ScrollbarRounding = 5f;
        st.TabRounding = 5f;
        st.WindowTitleAlign = new Vector2(0.015f, 0.5f);
    }

    /// <summary>
    /// Thin wrapper over ImGui.InputText for a managed byte buffer: the binding takes raw
    /// pointers, so pin the label and buffer and hand it their addresses. The edited text is
    /// the buffer's bytes up to the first NUL — decode with <c>Encoding.UTF8.GetString</c>.
    /// </summary>
    private static bool InputText(string label, byte[] buffer)
    {
        Span<byte> lbl = stackalloc byte[128];
        int n = Encoding.UTF8.GetBytes(label, lbl);
        lbl[Math.Min(n, lbl.Length - 1)] = 0;   // NUL-terminate
        fixed (byte* lp = lbl)
        fixed (byte* bp = buffer)
            return ImGui.InputText(lp, bp, (nuint)buffer.Length);
    }
}
