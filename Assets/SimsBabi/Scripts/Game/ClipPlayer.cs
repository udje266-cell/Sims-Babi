using System.Collections.Generic;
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

        readonly List<string> names = new List<string>();
        PlayableGraph graph;
        AnimationMixerPlayable mixer;
        int current;
        BodyGesture gestures;
        readonly Person person;

        public Transform Body { get; }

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
                if (names[i] == "Sit") seat += weight;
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
        public void Perform(Gesture gesture)
        {
            if (gestures == null) gestures = BodyGesture.Add(Body);
            gestures.Play(gesture);
        }

        /// <summary>Porte un bébé dans ses bras, ou le repose.</summary>
        public void Hold(bool isHolding)
        {
            if (gestures == null && !isHolding) return;
            if (gestures == null) gestures = BodyGesture.Add(Body);
            gestures.IsHolding = isHolding;
        }

        public void Dispose()
        {
            if (graph.IsValid()) graph.Destroy();
        }
    }
}
