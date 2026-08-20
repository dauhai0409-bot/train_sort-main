using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using TrainSort.Audio;
using Duc;
using TrainSort.Core;

namespace TrainSort.Tools.Editor
{
    public class ButtonSoundEditor : EditorWindow
    {
        [MenuItem("TrainSort/Tools/Add Button Sound to All Buttons")]
        public static void ShowWindow()
        {
            GetWindow<ButtonSoundEditor>("Button Sound Tool");
        }

        private void OnGUI()
        {
            GUILayout.Label("Button Sound Auto-Add Tool", EditorStyles.boldLabel);
            GUILayout.Space(10);

            EditorGUILayout.HelpBox(
                "Tool này sẽ tự động thêm ButtonSound/TabButtonSound component vào tất cả buttons trong scene hiện tại.\n\n" +
                "Bao gồm:\n" +
                "- Unity Button components → ButtonSound\n" +
                "- TabButton components → TabButtonSound",
                MessageType.Info
            );

            GUILayout.Space(10);

            if (GUILayout.Button("Add Button Sound to All Buttons in Scene", GUILayout.Height(30)))
            {
                AddButtonSoundToAllButtons();
            }

            GUILayout.Space(10);

            if (GUILayout.Button("Remove All Button Sound Components", GUILayout.Height(30)))
            {
                RemoveAllButtonSounds();
            }

            GUILayout.Space(10);

            EditorGUILayout.HelpBox(
                "Lưu ý: Tool sẽ bỏ qua các button đã có ButtonSound component.",
                MessageType.Warning
            );
        }

        private static void AddButtonSoundToAllButtons()
        {
            int addedCount = 0;
            int skippedCount = 0;

            Button[] buttons = FindObjectsOfType<Button>(true);
            foreach (Button button in buttons)
            {
                if (button.GetComponent<ButtonSound>() == null)
                {
                    button.gameObject.AddComponent<ButtonSound>();
                    addedCount++;
                }
                else
                {
                    skippedCount++;
                }
            }

            TabButton[] tabButtons = FindObjectsOfType<TabButton>(true);
            foreach (TabButton tabButton in tabButtons)
            {
                if (tabButton.GetComponent<TabButtonSound>() == null && 
                    tabButton.GetComponent<ButtonSound>() == null)
                {
                    tabButton.gameObject.AddComponent<TabButtonSound>();
                    addedCount++;
                }
                else
                {
                    skippedCount++;
                }
            }

            if (addedCount > 0)
            {
                EditorUtility.DisplayDialog(
                    "Hoàn thành",
                    $"Đã thêm ButtonSound vào {addedCount} buttons trong scene.\n" +
                    $"Bỏ qua {skippedCount} buttons đã có sẵn.",
                    "OK"
                );
            }
            else
            {
                EditorUtility.DisplayDialog(
                    "Thông báo",
                    "Tất cả buttons đã có ButtonSound component.",
                    "OK"
                );
            }
        }

        private static void RemoveAllButtonSounds()
        {
            if (!EditorUtility.DisplayDialog(
                "Xác nhận",
                "Bạn có chắc muốn xóa tất cả ButtonSound và TabButtonSound components trong scene?",
                "Xóa",
                "Hủy"
            ))
            {
                return;
            }

            int removedCount = 0;
            
            ButtonSound[] buttonSounds = FindObjectsOfType<ButtonSound>(true);
            foreach (ButtonSound buttonSound in buttonSounds)
            {
                DestroyImmediate(buttonSound);
                removedCount++;
            }
            
            TabButtonSound[] tabButtonSounds = FindObjectsOfType<TabButtonSound>(true);
            foreach (TabButtonSound tabButtonSound in tabButtonSounds)
            {
                DestroyImmediate(tabButtonSound);
                removedCount++;
            }

            EditorUtility.DisplayDialog(
                "Hoàn thành",
                $"Đã xóa {removedCount} button sound components.",
                "OK"
            );
        }
    }
}

