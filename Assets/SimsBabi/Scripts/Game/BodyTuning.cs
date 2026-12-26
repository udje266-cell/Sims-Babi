using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace SimsBabi.Game
{
    /// <summary>
    /// Curseurs du visage et du corps, repris d'UMA : chacun agrandit, déplace ou tourne des os.
    /// Lu dans Personnage/reglages, dans le même ordre que Wardrobe.Sliders, puis la corpulence.
    /// </summary>
    public static class BodyTuning
    {
        const int CurvePoints = 9;
        const int NoShape = 255;

        enum EffectKind : byte { Scale, Move, Turn, Pose }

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
        /// <param name="fatness">Corpulence de 0 à 1, tirée du poids : le dernier réglage du fichier.</param>
        public static void Apply(byte[] values, float fatness, Dictionary<string, Transform> bones)
        {
            int last = Sliders.Length - 1;
            for (int i = 0; i < last && i < values.Length; i++)
                foreach (Effect effect in Sliders[i].Effects) Apply(effect, effect.At(Share(values[i])), bones);
            foreach (Effect effect in Sliders[last].Effects) Apply(effect, effect.At(fatness), bones);
        }

        /// <summary>Force de chaque déformation du visage, par numéro de forme.</summary>
        public static Dictionary<int, float> ShapesOf(byte[] values)
        {
            var strengths = new Dictionary<int, float>();
            for (int i = 0; i < Sliders.Length && i < values.Length; i++)
            {
                float side = (Share(values[i]) - 0.5f) * 2f;
                int shape = side < 0f ? Sliders[i].LowShape : Sliders[i].HighShape;
                if (shape != NoShape && side != 0f) strengths[shape] = Mathf.Abs(side);
            }
            return strengths;
        }

        static float Share(byte value) => value <= 128 ? value / 256f : 0.5f + (value - 128) / 254f;

        static void Apply(Effect effect, float amount, Dictionary<string, Transform> bones)
        {
            if (Mathf.Abs(amount) < 0.0001f) return;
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
            var effect = new Effect { Kind = (EffectKind)reader.ReadByte(), Bone = bones[reader.ReadByte()], Vector = ReadVector(reader), Curve = new float[CurvePoints] };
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
