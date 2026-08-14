using System.Runtime.InteropServices;
using Hexa.NET.ImGui;
using SdlNs = Hexa.NET.SDL2;
using ImSdl = Hexa.NET.ImGui.Backends.SDL2;

namespace ImGuiTemplate;

/// <summary>
/// Entry point. Brings up an SDL2 window with a Dear ImGui (SDL_Renderer) backend,
/// runs the frame loop, and tears everything down cleanly on exit. All the per-frame
/// UI lives in <see cref="App"/>; this file is just the host and rarely needs editing.
/// </summary>
internal static unsafe class Program
{
    const uint SDL_INIT_VIDEO = 0x00000020u;
    const int SDL_WINDOWPOS_CENTERED = 0x2FFF0000;

    // SDL window flags.
    const uint SDL_WINDOW_MAXIMIZED = 0x00000080u;
    const uint SDL_WINDOW_RESIZABLE = 0x00000020u;
    const uint SDL_WINDOW_ALLOW_HIGHDPI = 0x00002000u;
    // SDL renderer flags.
    const uint SDL_RENDERER_ACCELERATED = 0x00000002u;
    const uint SDL_RENDERER_PRESENTVSYNC = 0x00000004u;

    static int Main(string[] args)
    {
        // In a single-file publish the native DLLs are extracted next to the host; make sure
        // Hexa's filename-based lookups can find them.
        PreloadBundledNativeLibraries();

        if (SdlNs.SDL.Init(SDL_INIT_VIDEO) != 0)
        {
            Console.Error.WriteLine("SDL_Init failed: " + SdlNs.SDL.GetErrorS());
            return 1;
        }

        // Restore the window's last size/position (see App/Settings for the persisted state).
        var settings = AppSettings.Load();
        int winW = settings.WinW > 200 ? settings.WinW : 1280;
        int winH = settings.WinH > 200 ? settings.WinH : 800;
        int winX = settings.WinX != int.MinValue ? settings.WinX : SDL_WINDOWPOS_CENTERED;
        int winY = settings.WinY != int.MinValue ? settings.WinY : SDL_WINDOWPOS_CENTERED;
        uint winFlags = SDL_WINDOW_RESIZABLE | SDL_WINDOW_ALLOW_HIGHDPI;
        if (settings.WinMaximized) winFlags |= SDL_WINDOW_MAXIMIZED;

        var window = SdlNs.SDL.CreateWindow(App.Title, winX, winY, winW, winH, winFlags);
        if (window.IsNull)
        {
            Console.Error.WriteLine("CreateWindow failed: " + SdlNs.SDL.GetErrorS());
            return 1;
        }

        var renderer = SdlNs.SDL.CreateRenderer(window, -1,
            SDL_RENDERER_ACCELERATED | SDL_RENDERER_PRESENTVSYNC);
        if (renderer.IsNull)
        {
            Console.Error.WriteLine("CreateRenderer failed: " + SdlNs.SDL.GetErrorS());
            return 1;
        }

        var ctx = ImGui.CreateContext();
        ImGui.SetCurrentContext(ctx);
        ImSdl.ImGuiImplSDL2.SetCurrentContext(ctx);

        var io = ImGui.GetIO();
        io.ConfigFlags |= ImGuiConfigFlags.NavEnableKeyboard;
        io.ConfigFlags |= ImGuiConfigFlags.DockingEnable;   // let windows dock to each other / the edges
        io.IniFilename = null;   // we persist our own layout in settings.json, not imgui.ini
        App.ApplyGlobalStyle();

        var bWindow = new ImSdl.SDLWindowPtr((ImSdl.SDLWindow*)(void*)window.Handle);
        var bRenderer = new ImSdl.SDLRendererPtr((ImSdl.SDLRenderer*)(void*)renderer.Handle);

        ImSdl.ImGuiImplSDL2.InitForSDLRenderer(bWindow, bRenderer);
        ImSdl.ImGuiImplSDL2.SDLRenderer2Init(bRenderer);

        Console.WriteLine("Init OK. ImGui " + ImGui.GetVersionS());

        var app = new App();

        bool running = true;
        while (running)
        {
            SdlNs.SDLEvent e = default;
            while (SdlNs.SDL.PollEvent(ref e) != 0)
            {
                ImSdl.ImGuiImplSDL2.ProcessEvent(new ImSdl.SDLEventPtr((ImSdl.SDLEvent*)&e));
                if (e.Type == (uint)SdlNs.SDLEventType.Quit)
                    running = false;
            }

            ImSdl.ImGuiImplSDL2.SDLRenderer2NewFrame();
            ImSdl.ImGuiImplSDL2.NewFrame();
            ImGui.NewFrame();

            app.Render(ref running);

            ImGui.Render();
            SdlNs.SDL.SetRenderDrawColor(renderer, 30, 30, 35, 255);
            SdlNs.SDL.RenderClear(renderer);
            ImSdl.ImGuiImplSDL2.SDLRenderer2RenderDrawData(ImGui.GetDrawData(), bRenderer);
            SdlNs.SDL.RenderPresent(renderer);
        }

        // Remember where the window ended up, but keep the last *windowed* rect rather than a
        // maximized one, so un-maximizing next launch lands somewhere sensible.
        uint fl = SdlNs.SDL.GetWindowFlags(window);
        settings.WinMaximized = (fl & SDL_WINDOW_MAXIMIZED) != 0;
        if (!settings.WinMaximized)
        {
            int w, h, x, y;
            SdlNs.SDL.GetWindowSize(window, &w, &h);
            SdlNs.SDL.GetWindowPosition(window, &x, &y);
            settings.WinW = w; settings.WinH = h; settings.WinX = x; settings.WinY = y;
        }
        settings.Save();

        ImSdl.ImGuiImplSDL2.SDLRenderer2Shutdown();
        ImSdl.ImGuiImplSDL2.Shutdown();
        ImGui.DestroyContext(ctx);
        SdlNs.SDL.DestroyRenderer(renderer);
        SdlNs.SDL.DestroyWindow(window);
        SdlNs.SDL.Quit();

        Console.WriteLine("Clean exit.");
        return 0;
    }

    /// <summary>
    /// Hexa loads its native libraries by filename. In a single-file build, preload the
    /// copies extracted by the .NET host so those filename-based lookups resolve normally.
    /// A no-op in a normal (non-bundled) run, where the DLLs sit next to the executable.
    /// </summary>
    private static void PreloadBundledNativeLibraries()
    {
        var nativeSearchPath = AppContext.GetData("NATIVE_DLL_SEARCH_DIRECTORIES") as string;
        if (string.IsNullOrWhiteSpace(nativeSearchPath)) return;

        string[] names = ["SDL2.dll", "cimgui.dll", "ImGuiImpl.dll", "ImGuiImplSDL2.dll"];
        foreach (string directory in nativeSearchPath.Split(Path.PathSeparator,
                     StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            foreach (string name in names)
            {
                string path = Path.Combine(directory, name);
                if (File.Exists(path)) NativeLibrary.Load(path);
            }
        }
    }
}
