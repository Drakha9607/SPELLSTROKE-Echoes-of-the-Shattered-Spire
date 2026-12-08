using UnityEngine;
using UnityEngine.UI;

// Draw Shuriken particles in the same overlay canvas as the fighters.
public sealed class BossAura : MaskableGraphic
{
    private ParticleSystem systemFx;
    private readonly ParticleSystem.Particle[] particles = new ParticleSystem.Particle[36];
    private bool border;
    private float nextEmission;

    internal static BossAura Attach(RectTransform parent, bool stone, bool border)
    {
        var root = new GameObject(border ? "Curse of Distraction" : "Enrage Aura", typeof(RectTransform));
        var rect = (RectTransform)root.transform;
        rect.SetParent(parent, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        var aura = root.AddComponent<BossAura>();
        aura.raycastTarget = false;
        aura.border = border;
        aura.color = stone ? new Color(.99f, .59f, .28f) : new Color(.68f, .38f, .97f);
        aura.systemFx = root.AddComponent<ParticleSystem>();
        aura.systemFx.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = aura.systemFx.main;
        main.useUnscaledTime = true;
        main.maxParticles = aura.particles.Length;
        var emission = aura.systemFx.emission;
        emission.enabled = false;
        var shape = aura.systemFx.shape;
        shape.enabled = false;
        root.GetComponent<ParticleSystemRenderer>().enabled = false;
        aura.systemFx.Play();
        return aura;
    }

    private void Update()
    {
        if (Time.unscaledTime >= nextEmission)
        {
            nextEmission = Time.unscaledTime + .045f;
            Rect r = rectTransform.rect;
            float angle = Time.unscaledTime * 23f;
            Vector2 offset = border
                ? new Vector2(Mathf.Sin(angle) * r.width * .48f, Mathf.Sign(Mathf.Cos(angle)) * (r.height * .5f + 3f))
                : new Vector2(Mathf.Sin(angle) * r.width * .2f, Mathf.Cos(angle) * r.height * .18f);
            var puff = new ParticleSystem.EmitParams {
                position = r.center + offset, velocity = Vector3.up * (border ? 1f : 18f),
                startLifetime = .65f, startSize = border ? 3f : 5f
            };
            systemFx.Emit(puff, 1);
        }
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        if (!systemFx) return;
        int count = systemFx.GetParticles(particles);
        for (int i = 0; i < count; i++)
        {
            var p = particles[i];
            float size = p.startSize * .5f;
            Color tint = color;
            tint.a = p.remainingLifetime / p.startLifetime * (border ? .35f : .8f);
            int index = mesh.currentVertCount;
            mesh.AddVert(p.position + Vector3.left * size, tint, Vector2.zero);
            mesh.AddVert(p.position + Vector3.up * size, tint, Vector2.zero);
            mesh.AddVert(p.position + Vector3.right * size, tint, Vector2.zero);
            mesh.AddVert(p.position + Vector3.down * size, tint, Vector2.zero);
            mesh.AddTriangle(index, index + 1, index + 2);
            mesh.AddTriangle(index, index + 2, index + 3);
        }
    }
}
