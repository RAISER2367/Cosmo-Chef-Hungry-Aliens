using UnityEngine;

[ExecuteAlways]
public class SkyboxRotator : MonoBehaviour
{
    [SerializeField] private Material skyboxMaterial;
    [SerializeField] private float rotationSpeed = 1.5f;

    private float _rotation;

    private void Update()
    {
        Material target = skyboxMaterial != null ? skyboxMaterial : RenderSettings.skybox;
        if (target == null || !target.HasProperty("_Rotation"))
            return;

        float delta = Application.isPlaying ? Time.deltaTime : Time.unscaledDeltaTime;
        _rotation = (_rotation + rotationSpeed * delta) % 360f;
        target.SetFloat("_Rotation", _rotation);
    }
}