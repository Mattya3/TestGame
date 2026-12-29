using System;
using System.Collections.Generic;
using UnityEngine;

public class CharacterEffectsPlayer : MonoBehaviour
{
    private static readonly int FACING_DIRECTION_PROPERTY_ID = Shader.PropertyToID(
        "_FacingDirection"
    );
    private static readonly int FORCE_DIRECTION_PROPERTY_ID = Shader.PropertyToID(
        "_ForceDirection"
    );

    private static Vector2 _FacingDirectionToVector(Character.FacingDirectionType facingDirection)
    {
        switch (facingDirection)
        {
            case Character.FacingDirectionType.Right:
                return Vector2.right;
            case Character.FacingDirectionType.Left:
                return Vector2.left;
            default:
                return Vector2.zero;
        }
    }

    [Serializable]
    private struct KeyedEffectPrefab
    {
        [SerializeField]
        private string _key;

        [SerializeField]
        private GameObject _effectPrefab;

        public EffectsCompositePlayer CreatePlayer(
            SoundEffectOutput soundEffectOutput,
            CameraMutableAccess cameraAccess,
            LocalTransformOffsetController transformOffsetController,
            Renderer renderer,
            Vector3 position,
            Quaternion rotation,
            Transform parent
        )
        {
            return new EffectsCompositePlayer(
                _effectPrefab,
                soundEffectOutput,
                cameraAccess,
                transformOffsetController,
                renderer,
                position,
                rotation,
                parent
            );
        }

        public string Key => _key;

        public bool HasValidPrefab => _effectPrefab != null;
    }

    [SerializeField]
    private Transform _sourceTransform;

    [SerializeField]
    private SoundEffectOutput _soundEffectOutput;

    [SerializeField]
    private CameraMutableAccess _cameraAccess;

    [SerializeField]
    private LocalTransformOffsetController _transformOffsetController;

    [SerializeField]
    private Renderer _renderer;

    [SerializeField]
    private List<KeyedEffectPrefab> _effectPrefabs = new List<KeyedEffectPrefab>();

    private Dictionary<string, EffectsCompositePlayer> _effectPlayers =
        new Dictionary<string, EffectsCompositePlayer>();

    private void Awake()
    {
        if (_sourceTransform == null)
            _sourceTransform = transform;

        foreach (var keyedPrefab in _effectPrefabs)
        {
            if (keyedPrefab.Key == null || keyedPrefab.Key.Trim() == "")
            {
                Debug.LogError("Effect key cannot be null or empty.");
                continue;
            }
            if (_effectPlayers.ContainsKey(keyedPrefab.Key))
            {
                Debug.LogError(
                    $"Duplicate effect key found: {keyedPrefab.Key}. Each effect must have a unique key."
                );
                continue;
            }
            if (!keyedPrefab.HasValidPrefab)
            {
                Debug.LogError($"Effect prefab for key '{keyedPrefab.Key}' is not set.");
                continue;
            }

            var player = keyedPrefab.CreatePlayer(
                _soundEffectOutput,
                _cameraAccess,
                _transformOffsetController,
                _renderer,
                _sourceTransform.position,
                _sourceTransform.rotation,
                _sourceTransform
            );
            _effectPlayers[keyedPrefab.Key] = player;
        }
    }

    private void OnDestroy()
    {
        foreach (var player in _effectPlayers.Values)
            player.Cleanup();
    }

    public void Play(
        string key,
        Character.FacingDirectionType facingDirection = Character.FacingDirectionType.None,
        Vector2 forceDirection = default
    )
    {
        Play(key, _sourceTransform.position, facingDirection, forceDirection);
    }

    public void Play(
        string key,
        Vector3 position,
        Character.FacingDirectionType facingDirection = Character.FacingDirectionType.None,
        Vector2 forceDirection = default
    )
    {
        if (_effectPlayers.TryGetValue(key, out var player))
        {
            player.SetVFXVector2Property(
                FACING_DIRECTION_PROPERTY_ID,
                _FacingDirectionToVector(facingDirection)
            );
            player.SetVFXVector2Property(FORCE_DIRECTION_PROPERTY_ID, forceDirection);
            player.PlayEffects(position);
        }
        else
        {
            Debug.LogError($"Effect with key '{key}' not found.");
        }
    }

    public void Stop(string key)
    {
        if (_effectPlayers.TryGetValue(key, out var player))
        {
            player.StopEffects();
        }
        else
        {
            Debug.LogError($"Effect with key '{key}' not found.");
        }
    }
}
