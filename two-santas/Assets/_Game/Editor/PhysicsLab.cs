using System;
using TwoSantas.Game;
using UnityEditor;
using UnityEngine;

namespace TwoSantas.EditorTools
{
    public sealed class PhysicsLab : EditorWindow
    {
        Vector2 scroll;
        GameRoot root;
        PhysicsTuning stored;
        string warning;

        [MenuItem("Two Santas/Physics Lab")]
        public static void Open()
        {
            var window = GetWindow<PhysicsLab>("물리 실험실");
            window.minSize = new Vector2(340, 385);
        }

        void OnInspectorUpdate() => Repaint();

        void OnGUI()
        {
            if (EditorApplication.isPlaying && !root) root = FindAnyObjectByType<GameRoot>();
            if (!EditorApplication.isPlaying || !root)
            {
                EditorGUILayout.HelpBox("Main 씬에서 재생을 누르면 슬라이더를 조절할 수 있어요.", MessageType.Info);
                return;
            }

            var current = PhysicsTuning.Current;
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button(EditorApplication.isPaused ? "계속하기" : "일시정지"))
                    EditorApplication.isPaused = !EditorApplication.isPaused;
                if (GUILayout.Button("다시 배치  R")) root.ResetArena();
                if (GUILayout.Button("기본값 복원")) Apply(new PhysicsTuning(), true);
            }
            if (current != PhysicsTuning.Current) return;

            if (!string.IsNullOrEmpty(warning)) EditorGUILayout.HelpBox(warning, MessageType.Warning);
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button(stored == null ? "현재 값 보관" : "보관 값과 교체"))
                {
                    var old = stored;
                    stored = current;
                    if (old != null) Apply(old, true);
                }
                if (GUILayout.Button("설정 복사")) GUIUtility.systemCopyBuffer = JsonUtility.ToJson(current);
                if (GUILayout.Button("설정 붙여넣기"))
                {
                    try
                    {
                        var data = GUIUtility.systemCopyBuffer;
                        if (data == null || !data.Contains("\"cooldown\"") || !data.Contains("\"red\""))
                            throw new ArgumentException();
                        var imported = new PhysicsTuning();
                        JsonUtility.FromJsonOverwrite(data, imported);
                        Apply(imported, true);
                    }
                    catch (ArgumentException)
                    {
                        warning = "실험실에서 복사한 설정인지, 수치가 범위 안에 있는지 확인하세요.";
                    }
                }
            }
            if (current != PhysicsTuning.Current) return;

            scroll = EditorGUILayout.BeginScrollView(scroll);
            var next = current.Copy();
            EditorGUI.BeginChangeCheck();
            Group("펀치");
            next.cooldown = Slider("펀치 간격 (초)", next.cooldown, .1f, 1);
            next.push = Slider("밀리는 거리 (m)", next.push, 0, 3);
            next.stun = Slider("래그돌 시간 (초)", next.stun, .05f, 1.2f);
            next.reach = Slider("타격 거리 (m)", next.reach, .5f, 3);
            next.angle = Slider("좌우 판정 각도 (°)", next.angle, 10, 180);
            Group("움직임");
            next.gravity = Slider("중력 (m/s²)", next.gravity, 4, 40);
            next.move = Slider("이동 속도 (배)", next.move, .3f, 2);
            next.jump = Slider("점프 높이 (배)", next.jump, .1f, 3);
            next.rise = Slider("무중력 상승 속도 (m/s)", next.rise, .1f, 4);
            next.speed = Slider("재생 속도 (배)", next.speed, .1f, 1.5f);
            Group("체형과 연출");
            next.size = Slider("몸 반지름 (배)", next.size, .6f, 1.6f);
            next.resize = Slider("크기 변화 시간 (초)", next.resize, .05f, 1);
            next.impact = Slider("화면 흔들림 (배)", next.impact, 0, 2);
            Group("시작 조건을 바꾸면 두 산타를 다시 배치합니다");
            next.red = EditorGUILayout.IntSlider("빨강 시작 질량", next.red, 0, 6);
            next.ceiling = Slider("천장 높이 (m)", next.ceiling, 2.2f, 8);
            bool changed = EditorGUI.EndChangeCheck();
            EditorGUILayout.EndScrollView();
            if (changed) Apply(next, next.red != current.red || next.ceiling != current.ceiling);
        }

        static float Slider(string label, float value, float min, float max)
        {
            float x = EditorGUILayout.Slider(label, value, min, max);
            return Mathf.Clamp(Mathf.Round(x * 100f) / 100f, min, max);
        }

        static void Group(string label)
        {
            EditorGUILayout.Space(8);
            EditorGUILayout.LabelField(label, EditorStyles.boldLabel);
        }

        void Apply(PhysicsTuning value, bool reset)
        {
            PhysicsTuning.Apply(value);
            if (reset) root.ResetArena();
            warning = null;
        }
    }
}
