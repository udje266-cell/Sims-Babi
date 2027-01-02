using System.Collections.Generic;
using SimsBabi.Core;
using UnityEngine;

namespace SimsBabi.Game
{
    /// <summary>Les gestes de la maison et ce que l'on tient en main : couteau et planche, fouet et bol, poêle, marmite, pilon et mortier, puis tasse, arrosoir, fer, chiffon, magazine... (Outils/metiers/objets.py).</summary>
    [DefaultExecutionOrder(200)]
    public sealed class CookTools : MonoBehaviour
    {
        /// <summary>Quand il cuisine tout seul, un geste chasse l'autre.</summary>
        static readonly Habit[] Turns = { Habit.Chop, Habit.Season, Habit.Cook, Habit.Pour, Habit.Flip, Habit.Cook };
        const float TurnSeconds = 6f, TossSeconds = 2.6f, PourSeconds = 3.4f, PoundSeconds = 1.1f, Palm = 0.07f, Ahead = 0.42f, Worktop = 0.92f, TableAhead = 0.4f, TableTop = 0.79f;

        readonly Dictionary<string, Transform> tools = new Dictionary<string, Transform>();
        Transform body, left, right;
        Shapes shapes;
        Furniture stove;
        Habit shown;
        float since;
        Vector3 top;

        public static CookTools Add(Transform body, Transform owner, Shapes shapes)
        {
            var added = owner.gameObject.AddComponent<CookTools>();
            added.body = body;
            added.shapes = shapes;
            foreach (Transform bone in body.GetComponentsInChildren<Transform>(true))
                if (bone.name == "LeftHand") added.left = bone;
                else if (bone.name == "RightHand") added.right = bone;
            return added;
        }

        /// <param name="played">Le geste de la recette jouée, ou None.</param>
        public static Habit Now(Habit played, float at) => played != Habit.None ? played : Turns[(int)(at / TurnSeconds) % Turns.Length];

        /// <summary>Le geste d'une étape, d'après son premier mot.</summary>
        public static Habit Of(string step)
        {
            switch (step.Split(' ', '-')[0])
            {
                case "Coupe": return Habit.Chop;
                case "Bats":
                case "Délaie": return Habit.Whisk;
                case "Verse":
                case "Filtre":
                case "Plonge": return Habit.Pour;
                case "Retourne": return Habit.Flip;
                case "Secoue": return Habit.Shake;
                case "Pile": return Habit.Pound;
                case "Assaisonne":
                case "Égraine": return Habit.Season;
                case "Forme": return Habit.Handle;
                default: return Habit.Cook;
            }
        }

        /// <summary>De 0 à 1 : la poêle saute d'un coup, puis redescend.</summary>
        public static float Toss(float at)
        {
            float part = Mathf.Repeat(at, TossSeconds) / TossSeconds;
            return part < 0.6f ? 0f : Mathf.Sin((part - 0.6f) / 0.4f * Mathf.PI);
        }

        /// <summary>De 0 à 1 : le bol se penche, verse, et se redresse.</summary>
        public static float Tilt(float at) => Mathf.Clamp01(1.8f * Mathf.Sin(at / PourSeconds * 2f * Mathf.PI) + 0.4f);

        /// <summary>De 0, au fond du mortier, à 1 : on monte doucement et on retombe vite.</summary>
        public static float Raise(float at)
        {
            float part = Mathf.Repeat(at, PoundSeconds) / PoundSeconds, fall = (part - 0.7f) / 0.3f;
            return part < 0.7f ? Mathf.SmoothStep(0f, 1f, part / 0.7f) : 1f - fall * fall;
        }

        public void Show(Habit habit, Furniture at)
        {
            stove = at ?? stove;
            if (habit == shown) return;
            shown = habit;
            since = Time.time;
            foreach (Transform tool in tools.Values) tool.gameObject.SetActive(false);
        }

        /// <summary>Son assiette, quand il en a une (voir Meals) : le plat, ce qu'il en reste, combien il en porte, où en est le geste, et s'il lave à un évier.</summary>
        public string Dish;
        public float Left = 1f, Done;
        public int Count = 1;
        public bool IsDirty, IsAtSink, HasOwnPlate;

        /// <summary>L'ustensile, posé ou tenu ; chargé la première fois qu'il sert.</summary>
        void Put(string name, Vector3 place, Quaternion turn, float scale = 1f, int copy = 0)
        {
            string key = copy == 0 ? name : name + copy;
            if (!tools.TryGetValue(key, out Transform tool))
            {
                if (!ModelStore.IsReady(name))
                {
                    if (wanted.Add(name)) ModelStore.Want(name, () => { });
                    return;
                }
                tools.Add(key, tool = shapes.AddModel(transform, name, Vector3.zero, 0f).transform);
            }
            if (!tool.gameObject.activeSelf) tool.gameObject.SetActive(true);
            tool.position = place;
            tool.rotation = turn;
            if (scale != 1f || scaled.Contains(key))
            {
                scaled.Add(key);
                tool.localScale = Vector3.one * Mathf.Max(0.001f, scale);
            }
        }

        readonly HashSet<string> scaled = new HashSet<string>(), wanted = new HashSet<string>();

        /// <summary>L'assiette et ce qu'il y a dedans ; une pile quand il en porte plusieurs.</summary>
        void PutPlate(Vector3 place, Quaternion turn, float food, float scale = 1f)
        {
            int count = Mathf.Clamp(Count, 1, Meals.MaxPlates);
            for (int i = 0; i < count; i++) Put("assiette", place + turn * Vector3.up * (PlateStep * i), turn, scale, i);
            string shownFood = IsDirty ? "repas_restes" : Dish;
            if (string.IsNullOrEmpty(shownFood)) return;
            if (food > 0.01f) Put(shownFood, place + turn * Vector3.up * (PlateStep * (count - 1)), turn, food * scale);
            else Hide(shownFood);
        }

        /// <summary>Entre deux assiettes empilées.</summary>
        public const float PlateStep = 0.011f;

        void Hide(string name)
        {
            if (tools.TryGetValue(name, out Transform tool) && tool.gameObject.activeSelf) tool.gameObject.SetActive(false);
        }

        /// <summary>La poêle et le couteau sont dessinés le manche devant : on les retourne.</summary>
        static readonly Quaternion Reversed = Quaternion.Euler(0f, 180f, 0f);

        /// <summary>Après les bras (BodyGesture).</summary>
        void LateUpdate()
        {
            if (shown == Habit.None || left == null || right == null) return;
            float at = Time.time;
            Quaternion facing = body.rotation;
            Vector3 ahead = facing * Vector3.forward, down = Vector3.down * Palm;
            Vector3 work = body.position + ahead * Ahead + Vector3.up * Worktop, leftHand = left.position + down + ahead * 0.03f, rightHand = right.position + down + ahead * 0.03f;
            switch (shown)
            {
                case Habit.Chop:
                    Vector3 board = new Vector3(work.x, Mathf.Min(leftHand.y, rightHand.y + 0.03f) - 0.03f, work.z);
                    if (top == Vector3.zero || (top - board).magnitude > 0.3f) top = board;
                    top = Vector3.Lerp(top, board, 1f - Mathf.Exp(-0.8f * Time.deltaTime));
                    Put("cuisine_planche", top, facing);
                    Put("cuisine_couteau", rightHand, facing * Quaternion.Euler(6f, -8f, 0f) * Reversed);
                    break;
                case Habit.Whisk:
                    Put("cuisine_bol", (leftHand + rightHand) * 0.5f + Vector3.down * 0.07f, facing);
                    Put("cuisine_fouet", rightHand, facing * Quaternion.Euler(18f * Mathf.Sin(at * 13f), 0f, 18f * Mathf.Cos(at * 13f)));
                    break;
                case Habit.Flip:
                    float toss = Toss(at);
                    Put("cuisine_poele", rightHand, facing * Quaternion.Euler(-16f * toss, 0f, 0f) * Reversed);
                    Put("cuisine_crepe", rightHand + ahead * 0.31f + Vector3.up * (0.02f + 0.34f * toss), facing * Quaternion.Euler(180f * Mathf.Repeat(at, TossSeconds) / TossSeconds * (toss > 0f ? 1f : 0f), 0f, 0f));
                    break;
                case Habit.Pour:
                    Put("cuisine_poele", leftHand, facing * Quaternion.Euler(0f, 14f, 0f) * Reversed);
                    Put("cuisine_bol", rightHand + ahead * 0.06f, facing * Quaternion.Euler(0f, 0f, 58f * Tilt(at)));
                    break;
                case Habit.Shake:
                    Put("cuisine_canari", (leftHand + rightHand) * 0.5f + ahead * 0.05f + Vector3.down * 0.06f, facing * Quaternion.Euler(4f * Mathf.Sin(at * 15f), 0f, 6f * Mathf.Sin(at * 15f)));
                    break;
                case Habit.Pound:
                    Vector3 floor = body.position + ahead * Ahead;
                    Put("cuisine_mortier", floor, facing);
                    Put("cuisine_pilon", new Vector3(floor.x, (leftHand.y + rightHand.y) * 0.5f, floor.z), facing);
                    break;
                case Habit.Season:
                    Put("cuisine_poele", leftHand, facing * Quaternion.Euler(0f, 14f, 0f) * Reversed);
                    break;
                case Habit.Cook:
                    Put("cuisine_marmite", leftHand + facing * new Vector3(0.14f, -0.06f, 0.1f), facing);
                    Put("cuisine_cuillere", rightHand, facing * Quaternion.Euler(12f * Mathf.Sin(at * 5.5f), 0f, 14f * Mathf.Cos(at * 5.5f)));
                    break;
                case Habit.Dine:
                    // Son propre plat est déjà sur la table (voir PlateView).
                    if (!HasOwnPlate) Put("objet_assiette", body.position + ahead * TableAhead + Vector3.up * TableTop, facing);
                    else Hide("objet_assiette");
                    Put("cuisine_cuillere", rightHand, facing * Quaternion.Euler(-78f + 40f * HomeTools.Bite(at), 0f, 0f));
                    break;
                case Habit.Serve:
                    float served = Mathf.Clamp01((Time.time - since) / 3.6f);
                    PutPlate(leftHand + facing * new Vector3(0.05f, 0.05f, 0.07f), facing * Quaternion.Euler(-4f, 0f, 0f), Mathf.Sqrt(served));
                    Put("cuisine_cuillere", rightHand, facing * Quaternion.Euler(-64f - 14f * HomeTools.Scoop(at), -65f * HomeTools.Scoop(at), 0f));
                    break;
                case Habit.Carry:
                    PutPlate((leftHand + rightHand) * 0.5f + ahead * 0.05f + Vector3.up * 0.06f, facing, IsDirty ? 1f : Left);
                    break;
                case Habit.Scrub:
                    // Propre, l'assiette file au placard.
                    float away = Mathf.Clamp01((Done - 0.93f) / 0.07f);
                    if (away < 1f) PutPlate(leftHand + facing * new Vector3(0.07f, 0.03f + 0.25f * away - 0.06f * HomeTools.Rinse(at), 0.07f), facing * Quaternion.Euler(-34f, 12f, -8f), 1f - Mathf.Clamp01(Done / 0.7f), 1f - away);
                    Put("eponge", rightHand + ahead * 0.03f, facing * Quaternion.Euler(-34f, 20f * Mathf.Sin(at * 7.5f), 0f));
                    if (IsAtSink) Hide("bassine_vaisselle");
                    else Put("bassine_vaisselle", body.position + ahead * 0.44f, facing);
                    if (HomeTools.Rinse(at) < 0.02f && HomeTools.Rinse(at - 0.5f) > 0.02f) Put("objet_filet_eau", leftHand + facing * new Vector3(0.09f, -0.08f, 0.06f), facing, 0.6f);
                    else Hide("objet_filet_eau");
                    break;
                case Habit.Sip:
                    Put("objet_tasse", rightHand + Vector3.up * 0.03f, facing * Quaternion.Euler(-38f * HomeTools.Sip(at), 0f, 0f));
                    break;
                case Habit.Lick:
                    Put("objet_glace", rightHand, facing);
                    break;
                case Habit.Feed:
                    Put("objet_flocons", leftHand + Vector3.up * 0.03f, facing);
                    Put("objet_miettes", rightHand + Vector3.down * (0.04f + 0.16f * Mathf.Repeat(at * 1.6f, 1f)), facing);
                    break;
                case Habit.Water:
                    float poured = HomeTools.Pour(at);
                    Quaternion can = facing * Quaternion.Euler(44f * poured, 0f, 0f);
                    Put("objet_arrosoir", rightHand + Vector3.down * 0.02f, can);
                    if (poured > 0.5f) Put("objet_filet_eau", rightHand + can * new Vector3(0f, -0.06f, 0.34f), facing);
                    else Hide("objet_filet_eau");
                    break;
                case Habit.Groom:
                    Put("objet_peigne", rightHand, facing * Quaternion.Euler(0f, 0f, 70f));
                    break;
                case Habit.Wipe:
                    Put("objet_chiffon", rightHand + ahead * 0.04f, facing);
                    break;
                case Habit.Iron:
                    Put("objet_fer", rightHand + Vector3.down * 0.03f, facing * Quaternion.Euler(0f, 90f, 0f));
                    break;
                case Habit.Write:
                    Put("objet_feutre", rightHand + ahead * 0.03f, facing * Quaternion.Euler(-20f, 0f, 0f));
                    break;
                case Habit.Browse:
                    Put("objet_magazine", (leftHand + rightHand) * 0.5f + Vector3.up * 0.05f, facing * Quaternion.Euler(-42f, 0f, 0f));
                    break;
                case Habit.Screw:
                    Put("objet_ampoule", rightHand + Vector3.up * 0.1f, facing * Quaternion.Euler(0f, 60f * Mathf.Sin(at * 5f), 0f));
                    break;
            }
        }
    }
}
