using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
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
        private static readonly (string ChronicleId, string SaveFile)[] Chronicles =
        {
            ("tutoriel", "partie-poc.json"),
            ("chronique-1", "partie-chronique-1.json")
        };

        [SerializeField]
        private StyleSheet _style;

        private VisualElement _root;
        private IReadOnlyList<IGameLauncher> _launchers;

        public static string SaveFolder { get; set; }

        private void OnEnable()
        {
            _root = GetComponent<UIDocument>().rootVisualElement;
            _root.styleSheets.Add(_style);
            try
            {
                _launchers = Chronicles.Select(chronicle => CreateLauncher(chronicle.ChronicleId, chronicle.SaveFile)).ToList();
                ShowHome();
            }
            catch (GameDataException error)
            {
                new ErrorWindow(_root, error.Message);
            }
        }

        private static IGameLauncher CreateLauncher(string chronicleId, string saveFile)
        {
            GameData data = new GameDataReader(Path.Combine(Application.streamingAssetsPath, "Veilleurs")).Read(chronicleId);
            return new GameLauncher(data, new FileSaveStore(Path.Combine(SaveFolder ?? Application.persistentDataPath, saveFile)), DrawSeed);
        }

        private static ulong DrawSeed()
        {
            return BitConverter.ToUInt64(Guid.NewGuid().ToByteArray(), 0);
        }

        private void ShowHome()
        {
            new HomeWindow(_root, _launchers, Open);
        }

        private void Open(IGameScreen screen)
        {
            new GameWindow(_root, screen, ShowHome);
        }
    }
}
