using EffectsCompositeComponent;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.VFX;

public abstract class EffectsCompositorBase : MonoBehaviour, IEffectsCompositor
{
    [SerializeField]
    [ShowIf(nameof(IsRoot))]
    private bool _playInUnscaledTime = false;

    [SerializeField]
    [ShowIf(nameof(IsRoot))]
    private bool _ignoreParentScale = true;

    [SerializeField]
    [FormerlySerializedAs("_playSpeedRate")]
    [ShowIf(nameof(IsRoot))]
    [Min(1e-3f)]
    private float _playbackSpeedRate = 1.0f;

    private IEffectsCompositor _parentCompositor;
    private Vector3 _originalLocalScale;

    private VisualEffect _visualEffect;
    private ISoundEffect[] _soundEffects;
    private ILightSourceEffect[] _lightSourceEffects;
    private ICameraEffect[] _cameraEffects;
    private ITransformEffect[] _transformEffects;
    private IRendererEffect[] _rendererEffects;
    private IInstantiationEffect[] _instantiationEffects;

    // ルートオブジェクトかどうかを判定するプロパティ
    // 親がいない場合はルート
    // あるいはいたとしても、IEffectsCompositorを実装したコンポーネントが親に存在しない場合もルートとみなす
    public bool IsRoot
    {
        get
        {
            if (transform.parent == null)
                return true;

            // エディタの場合はGetComponentInParentで検索
            if (Application.isEditor)
            {
                var parentCompositor = transform.parent.GetComponentInParent<IEffectsCompositor>();
                return parentCompositor == null;
            }
            // 実行時は_parentCompositorで判定
            else
            {
                return _parentCompositor == null;
            }
        }
    }

    protected virtual void Awake()
    {
        _parentCompositor = transform.parent?.GetComponentInParent<IEffectsCompositor>();
        _originalLocalScale = transform.localScale;

        _visualEffect = GetComponent<VisualEffect>();
        _soundEffects = GetComponents<ISoundEffect>();
        _lightSourceEffects = GetComponents<ILightSourceEffect>();
        _cameraEffects = GetComponents<ICameraEffect>();
        _transformEffects = GetComponents<ITransformEffect>();
        _rendererEffects = GetComponents<IRendererEffect>();
        _instantiationEffects = GetComponents<IInstantiationEffect>();
    }

    protected void InitializeComponents(
        SoundEffectOutput soundEffectOutput,
        CameraMutableAccess cameraAccess,
        LocalTransformOffsetController transformOffsetController,
        Renderer renderer,
        Transform instantiationParent
    )
    {
        _UpdateScale();

        if (_visualEffect != null)
            _visualEffect.pause = true;

        foreach (var soundEffect in _soundEffects)
        {
            soundEffect.Initialize(soundEffectOutput);
        }
        foreach (var lightSourceEffect in _lightSourceEffects)
        {
            lightSourceEffect.Initialize(PlayInUnscaledTime, PlaybackSpeedRate);
        }
        foreach (var cameraEffect in _cameraEffects)
        {
            cameraEffect.Initialize(cameraAccess, PlayInUnscaledTime, PlaybackSpeedRate);
        }
        foreach (var transformEffect in _transformEffects)
        {
            transformEffect.Initialize(
                transformOffsetController,
                PlayInUnscaledTime,
                PlaybackSpeedRate
            );
        }
        foreach (var rendererEffect in _rendererEffects)
        {
            rendererEffect.Initialize(renderer, PlayInUnscaledTime, PlaybackSpeedRate);
        }
        foreach (var instantiationEffect in _instantiationEffects)
        {
            instantiationEffect.Initialize(
                instantiationParent,
                PlayInUnscaledTime,
                PlaybackSpeedRate
            );
        }
    }

    protected void PlayComponents()
    {
        _UpdateScale();

        if (_visualEffect != null)
        {
            _visualEffect.Play();
        }
        foreach (var soundEffect in _soundEffects)
        {
            if (soundEffect.isEnabled)
                soundEffect.Play();
        }
        foreach (var lightSourceEffect in _lightSourceEffects)
        {
            if (lightSourceEffect.isEnabled)
                lightSourceEffect.Play();
        }
        foreach (var cameraEffect in _cameraEffects)
        {
            if (cameraEffect.isEnabled)
                cameraEffect.Play();
        }
        foreach (var transformEffect in _transformEffects)
        {
            if (transformEffect.isEnabled)
                transformEffect.Play();
        }
        foreach (var rendererEffect in _rendererEffects)
        {
            if (rendererEffect.isEnabled)
                rendererEffect.Play();
        }
        foreach (var instantiationEffect in _instantiationEffects)
        {
            if (instantiationEffect.isEnabled)
                instantiationEffect.Play();
        }
    }

    protected virtual void Update()
    {
        _UpdateScale();

        if (_visualEffect == null)
            return;

        // 時間スケールに対応するため、手動で更新
        var stepDeltaTime =
            (PlayInUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime) * PlaybackSpeedRate;
        _visualEffect.Simulate(stepDeltaTime);
    }

    // 親のEffectsCompositorBaseが存在する場合は、親の設定を優先
    public bool PlayInUnscaledTime =>
        _parentCompositor != null ? _parentCompositor.PlayInUnscaledTime : _playInUnscaledTime;
    public float PlaybackSpeedRate =>
        _parentCompositor != null ? _parentCompositor.PlaybackSpeedRate : _playbackSpeedRate;

    public abstract void Initialize(
        SoundEffectOutput soundEffectOutput,
        CameraMutableAccess cameraAccess,
        LocalTransformOffsetController transformOffsetController,
        Renderer renderer,
        Transform instantiationParent
    );
    public abstract void PlayEffects();
    public abstract void StopEffects();

    public virtual void SetVFXFloatProperty(int propertyId, float value)
    {
        if (_visualEffect == null)
            return;
        if (!_visualEffect.HasFloat(propertyId))
            return;

        _visualEffect.SetFloat(propertyId, value);
    }

    public virtual void SetVFXVector2Property(int propertyId, Vector2 value)
    {
        if (_visualEffect == null)
            return;
        if (!_visualEffect.HasVector2(propertyId))
            return;

        _visualEffect.SetVector2(propertyId, value);
    }

    private void _UpdateScale()
    {
        if (!_ignoreParentScale)
            return;
        if (transform.parent == null)
            return;

        var parentScale = transform.parent.lossyScale;
        if (
            Mathf.Approximately(parentScale.x, 0f)
            || Mathf.Approximately(parentScale.y, 0f)
            || Mathf.Approximately(parentScale.z, 0f)
        )
        {
            return;
        }

        transform.localScale = new Vector3(
            _originalLocalScale.x / parentScale.x,
            _originalLocalScale.y / parentScale.y,
            _originalLocalScale.z / parentScale.z
        );
    }
}
