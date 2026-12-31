using System.Collections.Generic;
using SimsBabi.Core;
using SimsBabi.Core.Online;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace SimsBabi.Game
{
    /// <summary>Joue les animations d'un modèle avec un fondu, sans Animator Controller à maintenir.</summary>
    public sealed class ClipPlayer
    {
        const float FadePerSecond = 5f;
        // Mesuré sur le geste « Run » : vitesse du pied au sol pour un corps à la taille du modèle.
        const float RunPace = 4.36f, WalkLimit = 2.2f, WalkRate = 1.25f;

        readonly List<string> names = new List<string>();
        PlayableGraph graph;
        AnimationMixerPlayable mixer;
        int current;
        BodyGesture gestures;
        readonly Person person;

        public Transform Body { get; }

        /// <summary>Faux dans une voiture, dont le plancher n'est pas à la hauteur du sol.</summary>
        public bool HasFloor
        {
            set { if (person != null) person.HasFloor = value; }
        }

        public ClipPlayer(GameObject body, string resource)
        {
            Body = body.transform;
            person = body.GetComponent<Person>();
            var animator = body.GetComponentInChildren<Animator>();
            AnimationClip[] clips = Resources.LoadAll<AnimationClip>(resource);
            if (animator == null || clips.Length == 0) return;

            animator.applyRootMotion = false;
            graph = PlayableGraph.Create(body.name);
            mixer = AnimationMixerPlayable.Create(graph, clips.Length);
            for (int i = 0; i < clips.Length; i++)
            {
                names.Add(clips[i].name);
                graph.Connect(AnimationClipPlayable.Create(graph, clips[i]), 0, mixer, i);
            }
            AnimationPlayableOutput.Create(graph, "Corps", animator).SetSourcePlayable(mixer);
            current = Mathf.Max(0, names.IndexOf("Idle"));
            mixer.SetInputWeight(current, 1f);
            graph.Play();
        }

        public void Play(string clip, float speed = 1f)
        {
            if (!graph.IsValid()) return;
            int index = names.IndexOf(clip);
            if (index >= 0) current = index;
            mixer.SetSpeed(speed);
        }

        /// <summary>Depuis le début : s'asseoir, se relever.</summary>
        public void Restart(string clip, float speed = 1f)
        {
            Play(clip, speed);
            if (graph.IsValid() && names[current] == clip) mixer.GetInput(current).SetTime(0d);
        }

        /// <summary>Durée d'une animation à la vitesse normale, en secondes ; 0 si le modèle ne l'a pas.</summary>
        public float LengthOf(string clip)
        {
            int index = names.IndexOf(clip);
            return index < 0 || !graph.IsValid() ? 0f : ((AnimationClipPlayable)mixer.GetInput(index)).GetAnimationClip().length;
        }

        /// <summary>Avance à cette allure : il marche, ou il court au-delà d'un pas vif. Les pieds suivent le sol, quelle que soit la taille.</summary>
        /// <param name="speed">En mètres par seconde.</param>
        /// <param name="tallness">Taille, en centimètres.</param>
        public void Move(float speed, float tallness)
        {
            if (speed > WalkLimit && names.Contains("Run")) Play("Run", speed / (RunPace * tallness / BodyMeasures.ModelHeight));
            else Play("Walk", WalkRate * speed / Walk.MetersPerSecond);
        }

        /// <summary>À appeler à chaque image pour faire avancer le fondu.</summary>
        public void Tick(float seconds)
        {
            if (!graph.IsValid()) return;
            float total = 0f;
            for (int i = 0; i < names.Count; i++)
                total += Fade(i, seconds);
            float seat = 0f, saddle = 0f;
            for (int i = 0; i < names.Count; i++)
            {
                float weight = mixer.GetInputWeight(i) / total;
                mixer.SetInputWeight(i, weight);
                if (names[i].StartsWith("Sit")) seat += weight;
                else if (names[i] == "Ride") saddle += weight;
            }
            if (person != null) person.Sit(seat, saddle);
        }

        float Fade(int index, float seconds)
        {
            float weight = Mathf.MoveTowards(mixer.GetInputWeight(index), index == current ? 1f : 0f, FadePerSecond * seconds);
            mixer.SetInputWeight(index, weight);
            return weight;
        }

        /// <summary>Ajoute un geste par-dessus l'animation en cours.</summary>
        public void Perform(Gesture gesture, Duet duet = null)
        {
            if (gestures == null) gestures = BodyGesture.Add(Body);
            gestures.Play(gesture, duet);
        }

        /// <summary>Un jeu de scène qui dure : dormir, se laver, taper au clavier. None pour s'arrêter.</summary>
        public void Do(Habit habit)
        {
            if (gestures == null && habit == Habit.None) return;
            if (gestures == null) gestures = BodyGesture.Add(Body);
            gestures.Habit = habit;
        }

        /// <summary>Porte un bébé dans ses bras, ou le repose.</summary>
        public void Hold(bool isHolding)
        {
            if (gestures == null && !isHolding) return;
            if (gestures == null) gestures = BodyGesture.Add(Body);
            gestures.IsHolding = isHolding;
        }

        /// <summary>Mains réunies devant soi, ou libres.</summary>
        public void Cuff(bool isCuffed)
        {
            if (gestures == null && !isCuffed) return;
            if (gestures == null) gestures = BodyGesture.Add(Body);
            gestures.IsCuffed = isCuffed;
        }

        /// <summary>Les mains occupées à une tâche de son métier, ou libres.</summary>
        public void Work(bool isWorking)
        {
            if (gestures == null && !isWorking) return;
            if (gestures == null) gestures = BodyGesture.Add(Body);
            gestures.IsWorking = isWorking;
        }

        public void Dispose()
        {
            if (graph.IsValid()) graph.Destroy();
        }
    }
}
