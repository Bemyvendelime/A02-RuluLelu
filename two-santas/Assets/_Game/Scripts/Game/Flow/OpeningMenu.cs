using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TwoSantas.Game
{
    // The island uses the actual game camera for its title and flight sequence.
    // Both playable bodies stay parked until the menu releases the course.
    public sealed partial class OpeningMenu : MonoBehaviour
    {
        internal enum ScreenState { Title, Story, Settings, Leaving }
        internal ScreenState State { get; private set; }
        internal int Page { get; private set; }
        internal bool AutoAdvance { get; private set; } = true;
        internal const float PageSeconds = 4.5f;
        const float W = 1600, H = 900;
        // Keep the original action indices, with replay beside start and exit last.
        static readonly int[] MenuOrder = { 0, 3, 1, 2 };
        static readonly string[] MenuLabels = { "게임 시작", "설정", "게임 종료", "이야기 다시 보기" };
        static Rect MenuRect(int row) => new Rect(96, 383 + row * 80, 425, 71);
        static readonly Rect StageRect = new Rect(96, 756, 229, 60);
        readonly Color paper = new Color32(249, 241, 218, 255);
        readonly Color ink = new Color32(36, 65, 60, 255);
        readonly Color pine = new Color32(22, 102, 87, 255);
        readonly Color gold = new Color32(255, 207, 111, 255);
        readonly Color spruce = new Color32(18, 59, 56, 255);
        readonly Color berry = new Color32(182, 43, 54, 255);
        readonly Color cream = new Color32(255, 246, 218, 255);
        Texture2D title, storyboard;
        Font font;
        GUIStyle label;
        AudioSource sound;
        AudioClip pageSound, bell;
        Camera menuCamera;
        Action beginCourse;
        float elapsed, pageFade, enterFade, selectedVolume;
        bool replay, destroying, legacyArt, canChoose, chooseStage;
        static bool stageShortcut;
        Vector2 pointer;
        int selection;
        KeyCode heldKey;

        public static bool TakeStageShortcut()
        {
            bool open = stageShortcut;
            stageShortcut = false;
            return open;
        }

        public static bool BypassForAutomation()
        {
            foreach (string arg in Environment.GetCommandLineArgs())
                if (arg == "-skipOpening" || arg == "-stageMenu" || arg == "-seesaw" || arg == "-fountain" || arg == "-santaTour" || arg == "-santaSurvival" ||
                    arg == "-santaCapture" || arg == "-santaLoopback" || arg.StartsWith("-atelier", StringComparison.Ordinal)) return true;
            return false;
        }

        public void Initialize(Action start)
        {
            beginCourse = start;
            stageShortcut = false;
            canChoose = TryGetComponent<GameRoot>(out var root) && root.islandCity;
            if (canChoose)
            {
                city = gameObject.AddComponent<SnowRun>();
                city.IslandCity = true;
                city.FrontEnd = this;
                QueuePreview();
            }
            else LoadPaperOpening();
            State = ScreenState.Title;
            enterFade = city ? 0 : 1;
            selectedVolume = Mathf.Clamp01(PlayerPrefs.GetFloat("TwoSantas.Volume", .75f));
            AudioListener.volume = selectedVolume;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            Application.targetFrameRate = 60;
            if (city) sound = gameObject.AddComponent<AudioSource>();
            else
            {
                menuCamera = new GameObject("Opening Camera").AddComponent<Camera>();
                menuCamera.transform.SetParent(transform, false);
                menuCamera.clearFlags = CameraClearFlags.SolidColor;
                menuCamera.backgroundColor = ink;
                menuCamera.cullingMask = 0;
                menuCamera.depth = 100;
                menuCamera.gameObject.AddComponent<AudioListener>();
                sound = menuCamera.gameObject.AddComponent<AudioSource>();
            }
            pageSound = MakeSound(true);
            bell = MakeSound(false);
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            font = Font.CreateDynamicFontFromOSFont("Malgun Gothic", 36);
#else
            font = Font.CreateDynamicFontFromOSFont(new[] {"Apple SD Gothic Neo", "Noto Sans CJK KR", "Arial"}, 36);
#endif
        }

        void LoadPaperOpening()
        {
            title = Resources.Load<Texture2D>("Opening/Parcel");
            legacyArt = !title;
            if (legacyArt) title = Resources.Load<Texture2D>("Opening/Title");
            storyboard = Resources.Load<Texture2D>("Opening/Story");
            if (!title || !storyboard) Debug.LogError("Opening illustrations are missing from Resources/Opening.");
            Debug.Log("OPENING title ready; course has not started.");
        }

        AudioClip MakeSound(bool page)
        {
            const int rate = 22050;
            float duration = page ? .24f : .65f;
            var samples = new float[(int)(rate * duration)];
            var random = new System.Random(37);
            float previous = 0;
            for (int i = 0; i < samples.Length; i++)
            {
                float t = i / (float)rate, fade = Mathf.Sin(Mathf.PI * t / duration);
                float noise = (float)random.NextDouble() * 2 - 1;
                samples[i] = page ? (noise - previous) * fade * .07f :
                    (Mathf.Sin(t * 2 * Mathf.PI * 660) + .35f * Mathf.Sin(t * 2 * Mathf.PI * 990)) * Mathf.Exp(-8 * t) * Mathf.Min(1, t * 100) * .13f;
                previous = noise;
            }
            var clip = AudioClip.Create(page ? "Paper turn" : "Opening bell", samples.Length, 1, rate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        void Update()
        {
            enterFade = Mathf.MoveTowards(enterFade, 0, Time.unscaledDeltaTime * 2);
            pageFade = Mathf.MoveTowards(pageFade, 0, Time.unscaledDeltaTime * 4);
            if (State == ScreenState.Leaving || recording) return;
            var pad = Gamepad.current;
            bool confirm = pad?.buttonSouth.wasPressedThisFrame == true;
            bool back = pad?.buttonEast.wasPressedThisFrame == true;
            if (State == ScreenState.Title)
            {
                if (pad?.dpad.down.wasPressedThisFrame == true) MoveSelection(1);
                if (pad?.dpad.up.wasPressedThisFrame == true) MoveSelection(-1);
                if (pad?.buttonWest.wasPressedThisFrame == true) ChooseStage();
                else if (confirm) ActivateMenu(selection);
            }
            else if (State == ScreenState.Settings)
            {
                if (back || confirm) CloseSettings();
                if (pad?.dpad.left.wasPressedThisFrame == true) SetVolume(selectedVolume - .05f);
                if (pad?.dpad.right.wasPressedThisFrame == true) SetVolume(selectedVolume + .05f);
            }
            else if (State == ScreenState.Story)
            {
                if (city)
                {
                    if (back || confirm || Mouse.current?.leftButton.wasPressedThisFrame == true && elapsed > .35f) Skip();
                    else if ((elapsed += Mathf.Min(.08f,Time.unscaledDeltaTime)) >= FlightLength) Finish();
                    return;
                }
                if (back) { Skip(); return; }
                if (pad?.buttonNorth.wasPressedThisFrame == true) AutoAdvance = !AutoAdvance;
                if (pad?.dpad.left.wasPressedThisFrame == true) { Previous(); return; }
                if (confirm || pad?.dpad.right.wasPressedThisFrame == true) { Next(); return; }
                if (AutoAdvance && Application.isFocused)
                {
                    elapsed += Time.unscaledDeltaTime;
                    if (elapsed >= PageSeconds) Next();
                }
            }
        }

        // IMGUI owns menu keyboard events; gameplay keeps its existing Input System controls.
        void HandleKeyboard(Event e)
        {
            if (recording) return;
            if (e.type == EventType.KeyUp) { if (heldKey == e.keyCode) heldKey = KeyCode.None; return; }
            if (e.type != EventType.KeyDown || e.keyCode == KeyCode.None || State == ScreenState.Leaving) return;
            if (heldKey == e.keyCode) { e.Use(); return; }
            heldKey = e.keyCode;
            bool confirm = e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter;
            bool back = e.keyCode == KeyCode.Escape;
            if (State == ScreenState.Title)
            {
                if (e.keyCode == KeyCode.DownArrow || e.keyCode == KeyCode.Tab) MoveSelection(1);
                if (e.keyCode == KeyCode.UpArrow) MoveSelection(-1);
                if (e.keyCode == KeyCode.M) ChooseStage();
                else if (confirm) ActivateMenu(selection);
            }
            else if (State == ScreenState.Settings)
            {
                if (back || confirm) CloseSettings();
                if (e.keyCode == KeyCode.LeftArrow) SetVolume(selectedVolume - .05f);
                if (e.keyCode == KeyCode.RightArrow) SetVolume(selectedVolume + .05f);
            }
            else if (State == ScreenState.Story)
            {
                if (city) { if (back || confirm || e.keyCode == KeyCode.Space) Skip(); }
                else if (back) Skip();
                else if (e.keyCode == KeyCode.LeftArrow) Previous();
                else if (e.keyCode == KeyCode.P) AutoAdvance = !AutoAdvance;
                else if (confirm || e.keyCode == KeyCode.Space || e.keyCode == KeyCode.RightArrow) Next();
            }
            e.Use();
        }

        void MoveSelection(int step)
        {
            int count = MenuOrder.Length;
            selection = MenuOrder[(Array.IndexOf(MenuOrder, selection) + step + count) % count];
        }

        void ChooseStage()
        {
            if (!canChoose || State != ScreenState.Title) return;
            chooseStage = true;
            State = ScreenState.Leaving;
            StartCoroutine(EnterGame());
        }

        internal void ActivateMenu(int index)
        {
            if (State != ScreenState.Title) return;
            selection = index;
            if (index == 0) BeginStory(false);
            else if (index == 1) State = ScreenState.Settings;
            else if (index == 2) Application.Quit();
            else if (index == 3) BeginStory(true);
        }

        internal void BeginStory(bool replayOnly)
        {
            if (State == ScreenState.Leaving) return;
            replay = replayOnly;
            AutoAdvance = true;
            State = ScreenState.Story;
            Cursor.visible = false;
            if (city) { elapsed = 0; enterFade = 0; city.LaunchFlight(); }
            else TurnTo(0);
        }
        void TurnTo(int index)
        {
            Page = index; elapsed = 0; pageFade = 1;
            if (sound) sound.PlayOneShot(pageSound);
            Debug.Log($"OPENING page {Page + 1}/6; replay={replay}");
        }
        internal void Next()
        {
            if (State != ScreenState.Story) return;
            if (Page < 5) TurnTo(Page + 1);
            else Finish();
        }
        internal void Previous()
        {
            if (State == ScreenState.Story && Page > 0) TurnTo(Page - 1);
        }
        internal void Skip() { if (State == ScreenState.Story) Finish(); }
        void Finish()
        {
            if (city) city.StopFlightAudio();
            if (replay) { State = ScreenState.Title; Cursor.visible = true; enterFade = .5f; return; }
            State = ScreenState.Leaving;
            StartCoroutine(EnterGame());
        }
        IEnumerator EnterGame()
        {
            if (city)
            {
                yield return null;
                city.ReleaseFlight(chooseStage);
                beginCourse?.Invoke();
                enabled = false;
                Destroy(this);
                yield break;
            }
            sound.PlayOneShot(bell);
            float seconds = 0;
            while (seconds < .55f) { seconds += Time.unscaledDeltaTime; enterFade = Mathf.Clamp01(seconds / .55f); yield return null; }
            menuCamera.gameObject.SetActive(false);
            Cursor.visible = true;
            // Wait a frame so the menu click/confirm key cannot become a gameplay input.
            yield return null;
            stageShortcut = chooseStage;
            beginCourse?.Invoke();
            Debug.Log("OPENING completed; course started once.");
            enabled = false;
            Destroy(this);
        }
        internal void SetVolume(float value)
        {
            selectedVolume = Mathf.Clamp01(value);
            AudioListener.volume = selectedVolume;
        }
        internal void CloseSettings()
        {
            PlayerPrefs.SetFloat("TwoSantas.Volume", selectedVolume);
            PlayerPrefs.Save();
            State = ScreenState.Title;
        }

        void Styles()
        {
            if (label != null) return;
            label = new GUIStyle(GUI.skin.label) { font = font, alignment = TextAnchor.MiddleLeft, wordWrap = false, richText = false, padding = new RectOffset() };
        }
        void Fill(Rect rect, Color color, float radius = 0)
        {
            if (QualitySettings.activeColorSpace == ColorSpace.Linear) color = color.linear;
            GUI.DrawTexture(rect, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, color, 0, radius);
        }
        void Text(Rect rect, string content, int size, Color color, bool bold = false, TextAnchor align = TextAnchor.MiddleLeft)
        {
            label.fontSize = size; label.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            label.normal.textColor = color; label.alignment = align;
            GUI.Label(rect, content, label);
        }
        bool Button(Rect rect, string content, bool primary = false)
        {
            bool hover = rect.Contains(Event.current.mousePosition);
            Fill(rect, primary ? gold : hover ? new Color32(218, 229, 212, 255) : new Color32(233, 233, 216, 255), 17);
            Text(rect, content, 23, ink, true, TextAnchor.MiddleCenter);
            return GUI.Button(rect, GUIContent.none, GUIStyle.none);
        }
        void OnGUI()
        {
            HandleKeyboard(Event.current);
            Styles();
            GUI.depth = -1000;
            GUI.color = Color.white;
            bool story = State == ScreenState.Story || (State == ScreenState.Leaving && !chooseStage);
            if (!city) Fill(new Rect(0, 0, Screen.width, Screen.height), story ? paper : spruce);
            float scale = Mathf.Min(Screen.width / W, Screen.height / H);
            Matrix4x4 original = GUI.matrix;
            GUI.matrix = Matrix4x4.TRS(new Vector3((Screen.width - W * scale) / 2, (Screen.height - H * scale) / 2), Quaternion.identity, Vector3.one * scale);
            if (story && city) DrawFlight();
            else if (story) DrawStory();
            else DrawTitle();
            if (State == ScreenState.Settings) DrawSettings();
            if (enterFade > 0) Fill(new Rect(0, 0, W, H), new Color(0, 0, 0, enterFade));
            GUI.matrix = original;
            GUI.color = Color.white;
        }
        // Keep pivot coordinates in the same 1600 × 900 space as the menu.
        static void RotateMark(float degrees, Vector2 point)
        {
            Vector3 pivot = point;
            GUI.matrix *= Matrix4x4.TRS(pivot, Quaternion.Euler(0, 0, degrees), Vector3.one)
                * Matrix4x4.Translate(-pivot);
        }
        void Star(float x, float y, float r, Color color)
        {
            Fill(new Rect(x - 1, y - r, 2, 2 * r), color);
            Fill(new Rect(x - r, y - 1, 2 * r, 2), color);
            var previous = GUI.matrix;
            RotateMark(45, new Vector2(x, y));
            float a = r * .4f;
            Fill(new Rect(x - a, y - a, 2 * a, 2 * a), color);
            GUI.matrix = previous;
        }

        // A tilted parcel printed beside the first line of the masthead.
        void ParcelMark()
        {
            var previous = GUI.matrix;
            RotateMark(12, new Vector2(522, 184));
            for (int s = -1; s <= 1; s += 2)
            {
                var turn = GUI.matrix;
                RotateMark(30 * s, new Vector2(522, 162));
                Fill(new Rect(522 + 14 * s - 17, 144, 34, 21), gold, 10);
                Fill(new Rect(522 + 14 * s - 12, 149, 24, 11), spruce, 6);
                GUI.matrix = turn;
            }
            Fill(new Rect(488, 166, 68, 52), berry, 5);
            Fill(new Rect(483, 162, 78, 15), berry, 3);
            Fill(new Rect(488, 175, 68, 4), new Color32(119, 37, 42, 255));
            Fill(new Rect(516, 161, 12, 57), gold, 2);
            Fill(new Rect(513, 154, 18, 12), gold, 5);
            GUI.matrix = previous;
            Star(563, 134, 11, gold);
            Star(472, 207, 7, cream);
        }

        void Headline(string text, int size, float y, float width, Color color)
        {
            label.fontStyle = FontStyle.Bold;
            label.fontSize = size;
            float measured = label.CalcSize(new GUIContent(text)).x;
            if (measured > width) size = Mathf.FloorToInt(size * width / measured);
            Text(new Rect(92, y - 64, width + 12, 128), text, size, color, true);
        }

        void DrawTitle()
        {
            if (city) DrawFlightTitle();
            else if (title && !legacyArt) GUI.DrawTexture(new Rect(0, 0, W, H), title, ScaleMode.StretchToFill, false);
            else if (title)
            {
                // The original team illustration has baked-in controls on the left.
                GUI.DrawTextureWithTexCoords(new Rect(640, 0, 960, H), title, new Rect(.4f, 0, .6f, 1));
                Fill(new Rect(636, 0, 4, H), gold);
            }
            if (!city)
            {
                Headline("두 산타와", 104, 173, 358, cream);
                Headline("여섯 개의 선물", 88, 277, 496, gold);
                ParcelMark();
            }

            bool interactive = State == ScreenState.Title;
            Vector2 mouse = Event.current.mousePosition;
            // A stationary mouse must never steal focus from a keyboard or gamepad.
            if (interactive && pointer != mouse)
            {
                pointer = mouse;
                for (int row = 0; row < MenuOrder.Length; row++)
                    if (MenuRect(row).Contains(mouse)) selection = MenuOrder[row];
            }
            for (int row = 0; row < MenuOrder.Length; row++)
            {
                Rect r = MenuRect(row);
                int action = MenuOrder[row];
                bool active = selection == action;
                if (active)
                {
                    Fill(r, gold, 11);
                    Fill(new Rect(r.x + 2, r.y + 2, r.width - 4, r.height - 4), berry, 9);
                    Star(r.x + 37, r.center.y, 13, gold);
                    Text(new Rect(r.xMax - 70, r.y, 60, r.height), "→", 32, gold, true, TextAnchor.MiddleCenter);
                }
                else Fill(new Rect(r.x + 33, r.center.y - 1, 9, 2), gold);
                Text(new Rect(r.x + 70, r.y, 277, r.height), MenuLabels[action], 31, cream, true);
                if (interactive && GUI.Button(r, GUIContent.none, GUIStyle.none)) ActivateMenu(action);
            }
            if (canChoose)
            {
                bool hover = interactive && StageRect.Contains(mouse);
                var key = new Rect(StageRect.x, StageRect.y + 10, 46, 40);
                Fill(key, hover ? cream : gold, 7);
                Text(key, "M", 23, spruce, true, TextAnchor.MiddleCenter);
                Text(new Rect(StageRect.x + 61, StageRect.y, 160, 60), "구간 선택", 24, hover ? cream : gold, true);
                if (interactive && GUI.Button(StageRect, GUIContent.none, GUIStyle.none)) ChooseStage();
            }
        }
        void DrawStory()
        {
            Fill(new Rect(0, 0, W, H), paper);
            if (storyboard)
            {
                // Show only the illustration, cropping away the sheet's handwritten panel numbers.
                float col = Page % 3, row = Page / 3;
                Rect uv = new Rect((col * 512 + 5) / 1536f, (1024 - (row * 512 + 506)) / 1024f, 501 / 1536f, 446 / 1024f);
                float width = H * 501 / 446;
                Rect drawing = new Rect((W - width) / 2, 0, width, H);
                GUI.DrawTextureWithTexCoords(drawing, storyboard, uv);
                if (pageFade > 0) Fill(drawing, new Color(paper.r, paper.g, paper.b, pageFade * .7f));
            }
        }
        void DrawSettings()
        {
            Fill(new Rect(0, 0, W, H), new Color(0, .06f, .05f, .68f));
            Fill(new Rect(490, 185, 620, 530), paper, 28);
            Text(new Rect(545, 224, 510, 65), "설정", 45, ink, true);
            Text(new Rect(545, 321, 510, 50), $"전체 음량    {Mathf.RoundToInt(selectedVolume * 100)}%", 27, ink, true);
            float newVolume = GUI.HorizontalSlider(new Rect(548, 397, 500, 32), selectedVolume, 0, 1);
            if (!Mathf.Approximately(newVolume, selectedVolume)) SetVolume(newVolume);
            Text(new Rect(545, 435, 510, 32), "← → 키로도 음량을 바꿀 수 있어요", 18, pine);
            if (Button(new Rect(545, 500, 510, 57), Screen.fullScreen ? "화면 모드  ·  전체 화면" : "화면 모드  ·  창 화면"))
                Screen.fullScreenMode = Screen.fullScreen ? FullScreenMode.Windowed : FullScreenMode.FullScreenWindow;
            if (Button(new Rect(545, 604, 510, 62), "저장하고 돌아가기", true)) CloseSettings();
        }
        void OnDestroy()
        {
            if (destroying) return;
            destroying = true;
            if (city && sound) Destroy(sound);
            if (menuCamera) Destroy(menuCamera.gameObject);
            if (pageSound) Destroy(pageSound);
            if (bell) Destroy(bell);
            if (font) Destroy(font);
        }
    }
}
