using System;
using System.IO;
using UnityEngine;
using UnityEngine.UIElements;
using Veilleurs.Adapters;
using Veilleurs.Core;
using Veilleurs.UI;

namespace Veilleurs.Bootstrap
{
    [RequireComponent(typeof(UIDocument))]
    public sealed class VeilleursApp : MonoBehaviour
    {
        [SerializeField]
        private StyleSheet _style;

        private VisualElement _root;
        private GameLauncher _launcher;

        public static string SaveFolder { get; set; }

        private void OnEnable()
        {
            _root = GetComponent<UIDocument>().rootVisualElement;
            _root.styleSheets.Add(_style);
            try
            {
                GameData data = new GameDataReader(Path.Combine(Application.streamingAssetsPath, "Veilleurs")).Read("tutoriel");
                _launcher = new GameLauncher(data, new FileSaveStore(Path.Combine(SaveFolder ?? Application.persistentDataPath, "partie-poc.json")), DrawSeed);
                ShowHome();
            }
            catch (GameDataException error)
            {
                new ErrorWindow(_root, error.Message);
            }
        }

        private static ulong DrawSeed()
        {
            return BitConverter.ToUInt64(Guid.NewGuid().ToByteArray(), 0);
        }

        private void ShowHome()
        {
            new HomeWindow(_root, _launcher, Open);
        }

        private void Open(IGameScreen screen)
        {
            new GameWindow(_root, screen, ShowHome);
        }
    }
}
