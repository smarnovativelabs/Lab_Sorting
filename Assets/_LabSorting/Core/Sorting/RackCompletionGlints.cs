using UnityEngine;
using UnityEngine.Rendering;
namespace LabSorting.Sorting
{
    public sealed partial class SortingFeedback
    {
        ParticleSystem gold;
        Material goldMaterial;
        Texture2D glint;
        public int BurstCount { get; private set; }
        void BuildGold()
        {
            var template = dust ? dust.GetComponent<ParticleSystemRenderer>().sharedMaterial : null;
            var shader = template ? template.shader : Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (!shader || !shader.isSupported) return;
            var particles = new GameObject("Rack completion glints");
            particles.transform.SetParent(transform,false);
            gold = particles.AddComponent<ParticleSystem>();
            gold.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = gold.main;
            main.loop = false; main.playOnAwake = false; main.maxParticles = 24;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = gold.emission; emission.enabled = false;
            var shape = gold.shape; shape.enabled = false;
            var size = gold.sizeOverLifetime; size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f,AnimationCurve.Linear(0,1,1,0));
            glint = new Texture2D(32,32,TextureFormat.RGBA32,false) { wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[32*32];
            for (int y=0; y<32; y++) for (int x=0; x<32; x++)
            {
                float dx = Mathf.Abs((x-15.5f)/15.5f), dy = Mathf.Abs((y-15.5f)/15.5f);
                float alpha = Mathf.Clamp01(1-Mathf.Max(dx,dy)-4*Mathf.Min(dx,dy));
                pixels[y*32+x] = new Color(1,1,1,Mathf.Sqrt(alpha));
            }
            glint.SetPixels32(pixels);
            glint.Apply(false,true);
            goldMaterial = new Material(shader);
            goldMaterial.SetTexture("_BaseMap",glint);
            goldMaterial.SetFloat("_Surface",1); goldMaterial.SetFloat("_ZWrite",0);
            goldMaterial.SetFloat("_SrcBlend",(float)BlendMode.SrcAlpha);
            goldMaterial.SetFloat("_DstBlend",(float)BlendMode.OneMinusSrcAlpha);
            goldMaterial.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); goldMaterial.renderQueue=3050;
            particles.GetComponent<ParticleSystemRenderer>().sharedMaterial=goldMaterial;
        }

        void EmitGold(SortItem arrival)
        {
            if (!arrival || !arrival.hitbox || !session || !session.player) return;
            if (!gold) BuildGold();
            if (!gold) return;
            var centre=arrival.hitbox.bounds.center;
            BurstCount++;
            var camera = session.player.view.transform;
            var front = (camera.position-centre).normalized;
            var origin = centre + front * (arrival.hitbox.bounds.extents.magnitude*.85f);
            gold.Play();
            for (int i=0; i<24; i++)
            {
                float angle = i*2.39996f;
                var radial = camera.right*Mathf.Cos(angle)+camera.up*Mathf.Sin(angle);
                var p = new ParticleSystem.EmitParams {
                    position = origin+radial*(.025f+.019f*(i%5)),
                    velocity = radial*(.28f+.075f*(i%6))+Vector3.up*.10f,
                    startSize = .035f+.009f*(i%4), startLifetime=.40f+.04f*(i%5),
                    startColor = i%3==0 ? new Color(1,.95f,.68f) : new Color(1,.69f,.13f)
                };
                gold.Emit(p,1);
            }
        }

    }
}
