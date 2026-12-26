using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace SimsBabi.Game
{
    /// <summary>
    /// Curseurs du visage et du corps : chacun agrandit, déplace ou tourne des os, ou pousse une forme du maillage.
    /// Lu dans Personnage/reglages, dans le même ordre que Wardrobe.Sliders, puis la corpulence,
    /// puis ce qui distingue toujours une femme et un homme.
    /// </summary>
    public static class BodyTuning
    {
        const int CurvePoints = 9;
        const int NoShape = 255;

        enum EffectKind : byte { Scale, Move, Turn, Pose, Shape }

        sealed class BonePose
        {
            public string Bone;
            public Vector3 Move, Scale;
            public Quaternion Turn;
        }

        sealed class Effect
        {
            public EffectKind Kind;
            public string Bone;
            /// <summary>Numéro de la forme du maillage, pour EffectKind.Shape.</summary>
            public int Shape;
            /// <summary>Échelle ou déplacement ; pour une rotation, l'axe multiplié par l'angle en radians.</summary>
            public Vector3 Vector;
            public float[] Curve;
            public BonePose[] Poses;

            public float At(float value)
            {
                float place = Mathf.Clamp01(value) * (CurvePoints - 1);
                int i = Mathf.Min((int)place, CurvePoints - 2);
                return Curve[i] + (Curve[i + 1] - Curve[i]) * (place - i);
            }
        }

        sealed class Slider
        {
            public int LowShape, HighShape;
            public Effect[] Effects;
        }

        static readonly Slider[] Sliders = Read();

        /// <summary>Change les os du squelette. Il doit être au repos.</summary>
        /// <param name="values">Un curseur par octet ; 128 est la position neutre.</param>
        /// <param name="fatness">Corpulence de 0 à 1, tirée du poids.</param>
        /// <param name="sex">0 = femme, 1 = homme.</param>
        public static void Apply(byte[] values, float fatness, int sex, Dictionary<string, Transform> bones)
        {
            for (int i = 0; i < Sliders.Length; i++)
            {
                float position = PositionOf(i, values, fatness, sex);
                if (position < 0f) continue;
                foreach (Effect effect in Sliders[i].Effects) Apply(effect, effect.At(position), bones);
            }
        }

        /// <summary>Force de chaque déformation du maillage, par numéro de forme.</summary>
        public static Dictionary<int, float> ShapesOf(byte[] values, float fatness, int sex)
        {
            var strengths = new Dictionary<int, float>();
            for (int i = 0; i < Sliders.Length; i++)
            {
                float position = PositionOf(i, values, fatness, sex);
                if (position < 0f) continue;
                float side = (position - 0.5f) * 2f;
                Push(strengths, side < 0f ? Sliders[i].LowShape : Sliders[i].HighShape, Mathf.Abs(side));
                foreach (Effect effect in Sliders[i].Effects)
                    if (effect.Kind == EffectKind.Shape) Push(strengths, effect.Shape, effect.At(position));
            }
            return strengths;
        }

        static void Push(Dictionary<int, float> strengths, int shape, float amount)
        {
            if (shape == NoShape || Mathf.Abs(amount) < 0.0001f) return;
            strengths.TryGetValue(shape, out float before);
            strengths[shape] = before + amount;
        }

        /// <summary>Position d'un réglage, de 0 à 1 ; négative s'il ne concerne pas ce personnage.</summary>
        static float PositionOf(int slider, byte[] values, float fatness, int sex)
        {
            int fatnessPlace = Sliders.Length - 3;
            if (slider == fatnessPlace) return fatness;
            if (slider > fatnessPlace) return slider - fatnessPlace - 1 == sex ? 0.5f : -1f;
            return slider < values.Length ? Share(values[slider]) : 0.5f;
        }

        static float Share(byte value) => value <= 128 ? value / 256f : 0.5f + (value - 128) / 254f;

        static void Apply(Effect effect, float amount, Dictionary<string, Transform> bones)
        {
            if (effect.Kind == EffectKind.Shape || Mathf.Abs(amount) < 0.0001f) return;
            if (effect.Kind == EffectKind.Pose)
            {
                foreach (BonePose pose in effect.Poses)
                {
                    if (!bones.TryGetValue(pose.Bone, out Transform posed)) continue;
                    posed.localPosition += pose.Move * amount;
                    posed.localRotation = posed.localRotation * Quaternion.LerpUnclamped(Quaternion.identity, pose.Turn, amount);
                    posed.localScale = Multiply(posed.localScale, Vector3.one + (pose.Scale - Vector3.one) * amount);
                }
                return;
            }
            if (!bones.TryGetValue(effect.Bone, out Transform bone)) return;
            if (effect.Kind == EffectKind.Scale) bone.localScale = Multiply(bone.localScale, Vector3.one + effect.Vector * amount);
            else if (effect.Kind == EffectKind.Move) bone.localPosition += effect.Vector * amount;
            else bone.localRotation = bone.localRotation * Quaternion.AngleAxis(effect.Vector.magnitude * amount * Mathf.Rad2Deg, effect.Vector.normalized);
        }

        static Vector3 Multiply(Vector3 a, Vector3 b) => new Vector3(a.x * b.x, a.y * b.y, a.z * b.z);

        static Slider[] Read()
        {
            using (var reader = new BinaryReader(new MemoryStream(Resources.Load<TextAsset>("Personnage/reglages").bytes), Encoding.UTF8))
            {
                var bones = new string[reader.ReadByte()];
                for (int i = 0; i < bones.Length; i++) bones[i] = reader.ReadString();
                var sliders = new Slider[reader.ReadByte()];
                for (int i = 0; i < sliders.Length; i++)
                {
                    int low = reader.ReadByte(), high = reader.ReadByte();
                    var effects = new Effect[reader.ReadByte()];
                    for (int j = 0; j < effects.Length; j++) effects[j] = ReadEffect(reader, bones);
                    sliders[i] = new Slider { LowShape = low, HighShape = high, Effects = effects };
                }
                return sliders;
            }
        }

        static Effect ReadEffect(BinaryReader reader, string[] bones)
        {
            var kind = (EffectKind)reader.ReadByte();
            int target = reader.ReadByte();
            var effect = new Effect
            {
                Kind = kind, Shape = target, Bone = kind == EffectKind.Shape ? null : bones[target], Vector = ReadVector(reader), Curve = new float[CurvePoints]
            };
            for (int i = 0; i < CurvePoints; i++) effect.Curve[i] = reader.ReadSingle();
            effect.Poses = new BonePose[reader.ReadByte()];
            for (int i = 0; i < effect.Poses.Length; i++)
            {
                var pose = new BonePose { Bone = bones[reader.ReadByte()], Move = ReadVector(reader) };
                float x = reader.ReadSingle(), y = reader.ReadSingle(), z = reader.ReadSingle(), w = reader.ReadSingle();
                pose.Turn = new Quaternion(x, y, z, w);
                pose.Scale = ReadVector(reader);
                effect.Poses[i] = pose;
            }
            return effect;
        }

        static Vector3 ReadVector(BinaryReader reader)
        {
            float x = reader.ReadSingle(), y = reader.ReadSingle(), z = reader.ReadSingle();
            return new Vector3(x, y, z);
        }
    }
}
