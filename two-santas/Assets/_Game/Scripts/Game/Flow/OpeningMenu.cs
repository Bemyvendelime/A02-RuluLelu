using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TwoSantas.Game
{
    // The course is created only after the opening, so no physics, input or timers run behind it.
    public sealed class OpeningMenu : MonoBehaviour
    {
        internal enum ScreenState { Title, Story, Settings, Leaving }
        internal ScreenState State { get; private set; }
        internal int Page { get; private set; }
        internal bool AutoAdvance { get; private set; } = true;
        internal const float PageSeconds = 4.5f;
        const float W = 1600, H = 900;
        readonly Rect[] menuRects = {
            new Rect(103, 420, 365, 106), new Rect(124, 548, 290, 74),
            new Rect(124, 640, 290, 74), new Rect(126, 733, 310, 45)
        };
        readonly Color paper = new Color32(249, 241, 218, 255);
        readonly Color ink = new Color32(36, 65, 60, 255);
        readonly Color pine = new Color32(22, 102, 87, 255);
        readonly Color gold = new Color32(244, 192, 79, 255);
        Texture2D title, storyboard;
        Font font;
        GUIStyle label;
        AudioSource sound;
        AudioClip pageSound, bell;
        Camera menuCamera;
        Action beginCourse;
        float elapsed, pageFade, enterFade, selectedVolume;
        bool replay, destroying;
        int selection;
        KeyCode heldKey;

        public static bool BypassForAutomation()
        {
            foreach (string arg in Environment.GetCommandLineArgs())
                if (arg == "-skipOpening" || arg == "-stageMenu" || arg == "-seesaw" || arg == "-santaTour" || arg == "-santaSurvival" ||
                    arg == "-santaCapture" || arg == "-santaLoopback" || arg.StartsWith("-atelier", StringComparison.Ordinal)) return true;
            return false;
        }

        public void Initialize(Action start)
        {
            beginCourse = start;
            title = Resources.Load<Texture2D>("Opening/Title");
            storyboard = Resources.Load<Texture2D>("Opening/Story");
            State = ScreenState.Title;
            enterFade = 1;
            selectedVolume = Mathf.Clamp01(PlayerPrefs.GetFloat("TwoSantas.Volume", .75f));
            AudioListener.volume = selectedVolume;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            Application.targetFrameRate = 60;
            menuCamera = new GameObject("Opening Camera").AddComponent<Camera>();
            menuCamera.transform.SetParent(transform, false);
            menuCamera.clearFlags = CameraClearFlags.SolidColor;
            menuCamera.backgroundColor = ink;
            menuCamera.cullingMask = 0;
            menuCamera.depth = 100;
            menuCamera.gameObject.AddComponent<AudioListener>();
            sound = menuCamera.gameObject.AddComponent<AudioSource>();
            pageSound = MakeSound(true);
            bell = MakeSound(false);
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            font = Font.CreateDynamicFontFromOSFont("Malgun Gothic", 36);
#else
            font = Font.CreateDynamicFontFromOSFont(new[] {"Apple SD Gothic Neo", "Noto Sans CJK KR", "Arial"}, 36);
#endif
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
            if (State == ScreenState.Leaving) return;
            var pad = Gamepad.current;
            bool confirm = pad?.buttonSouth.wasPressedThisFrame == true;
            bool back = pad?.buttonEast.wasPressedThisFrame == true;
            if (State == ScreenState.Title)
            {
                if (pad?.dpad.down.wasPressedThisFrame == true) selection = (selection + 1) % 4;
                if (pad?.dpad.up.wasPressedThisFrame == true) selection = (selection + 3) % 4;
                if (confirm) ActivateMenu(selection);
            }
            else if (State == ScreenState.Settings)
            {
                if (back || confirm) CloseSettings();
                if (pad?.dpad.left.wasPressedThisFrame == true) SetVolume(selectedVolume - .05f);
                if (pad?.dpad.right.wasPressedThisFrame == true) SetVolume(selectedVolume + .05f);
            }
            else if (State == ScreenState.Story)
            {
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
            if (e.type == EventType.KeyUp) { if (heldKey == e.keyCode) heldKey = KeyCode.None; return; }
            if (e.type != EventType.KeyDown || e.keyCode == KeyCode.None || State == ScreenState.Leaving) return;
            if (heldKey == e.keyCode) { e.Use(); return; }
            heldKey = e.keyCode;
            bool confirm = e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter;
            bool back = e.keyCode == KeyCode.Escape;
            if (State == ScreenState.Title)
            {
                if (e.keyCode == KeyCode.DownArrow || e.keyCode == KeyCode.Tab) selection = (selection + 1) % 4;
                if (e.keyCode == KeyCode.UpArrow) selection = (selection + 3) % 4;
                if (confirm) ActivateMenu(selection);
            }
            else if (State == ScreenState.Settings)
            {
                if (back || confirm) CloseSettings();
                if (e.keyCode == KeyCode.LeftArrow) SetVolume(selectedVolume - .05f);
                if (e.keyCode == KeyCode.RightArrow) SetVolume(selectedVolume + .05f);
            }
            else if (State == ScreenState.Story)
            {
                if (back) Skip();
                else if (e.keyCode == KeyCode.LeftArrow) Previous();
                else if (e.keyCode == KeyCode.P) AutoAdvance = !AutoAdvance;
                else if (confirm || e.keyCode == KeyCode.Space || e.keyCode == KeyCode.RightArrow) Next();
            }
            e.Use();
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
            TurnTo(0);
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
            if (replay) { State = ScreenState.Title; Cursor.visible = true; enterFade = .5f; return; }
            State = ScreenState.Leaving;
            StartCoroutine(EnterGame());
        }
        IEnumerator EnterGame()
        {
            sound.PlayOneShot(bell);
            float seconds = 0;
            while (seconds < .55f) { seconds += Time.unscaledDeltaTime; enterFade = Mathf.Clamp01(seconds / .55f); yield return null; }
            menuCamera.gameObject.SetActive(false);
            Cursor.visible = true;
            // Wait a frame so the menu click/confirm key cannot become a gameplay input.
            yield return null;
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
            label = new GUIStyle(GUI.skin.label) { font = font, alignment = TextAnchor.MiddleLeft, wordWrap = true, richText = false };
        }
        void Fill(Rect rect, Color color, float radius = 0)
        {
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
            Fill(new Rect(0, 0, Screen.width, Screen.height), State == ScreenState.Story ? paper : ink);
            float scale = Mathf.Min(Screen.width / W, Screen.height / H);
            Matrix4x4 original = GUI.matrix;
            GUI.matrix = Matrix4x4.TRS(new Vector3((Screen.width - W * scale) / 2, (Screen.height - H * scale) / 2), Quaternion.identity, Vector3.one * scale);
            if (State == ScreenState.Story || State == ScreenState.Leaving) DrawStory();
            else DrawTitle();
            if (State == ScreenState.Settings) DrawSettings();
            if (enterFade > 0) Fill(new Rect(0, 0, W, H), new Color(0, 0, 0, enterFade));
            GUI.matrix = original;
            GUI.color = Color.white;
        }
        void DrawTitle()
        {
            if (title) GUI.DrawTexture(new Rect(0, 0, W, H), title, ScaleMode.StretchToFill);
            else { Fill(new Rect(0, 0, W, H), pine); Text(new Rect(100, 140, 900, 180), "두 산타와 열 개의 선물", 65, paper, true); }
            if (State != ScreenState.Title) return;
            for (int i = 0; i < menuRects.Length; i++)
            {
                Rect rect = menuRects[i];
                bool hover = rect.Contains(Event.current.mousePosition);
                if (hover) Fill(rect, new Color(1, 1, 1, .12f), 38);
                if (selection == i) Fill(new Rect(rect.x - 19, rect.center.y - 5, 10, 10), gold, 5);
                if (!title) Text(rect, new[] {"게임 시작", "설정", "종료", "이야기 다시 보기"}[i], 30, paper, true);
                if (GUI.Button(rect, GUIContent.none, GUIStyle.none)) ActivateMenu(i);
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
            if (menuCamera) Destroy(menuCamera.gameObject);
            if (pageSound) Destroy(pageSound);
            if (bell) Destroy(bell);
            if (font) Destroy(font);
        }
    }
}
