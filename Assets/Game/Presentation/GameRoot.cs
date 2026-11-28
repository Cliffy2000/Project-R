// Scene entry point. In Play mode it runs the game (main.js); in Edit mode it only
// builds the field so the scene shows the real backdrop and standees.

using AdvDeck.Core;
using UnityEngine;

namespace AdvDeck.Presentation
{
    [ExecuteAlways]
    public sealed class GameRoot : MonoBehaviour
    {
        [SerializeField] Camera fieldCamera;

        FieldView _field;

        void OnEnable()
        {
            if (fieldCamera == null) return;
            _field = new FieldView(fieldCamera, transform);
            _field.Sync(GameEngine.CreateGame(1));
            _field.Tick();
        }

        void OnDisable()
        {
            _field?.Dispose();
            _field = null;
        }

        void Update()
        {
            _field?.Tick();
        }
    }
}
