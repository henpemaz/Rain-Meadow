using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using HarmonyLib;
using UnityEngine;
using Random = UnityEngine.Random;

namespace RainMeadow
{
    internal class StateProfiler
    {
        public static StateProfiler? Instance;

        public enum StateForm
        {
            Default,
            EntityFeed
        }

        public Dictionary<Type, StateTimeRep> dataTime = [];
        public Dictionary<(Type type, StateForm form), StateSizeRep> dataSize = [];
        private StateSizeRep? currentlyWritingIn = null;

        public StateProfiler()
        {
            Instance = this;
        }
        public (Type type, StateForm form) GetForm(OnlineState state)
        {
            if (state is EntityFeedState entityFeedState 
                && entityFeedState.entityState is OnlineEntity.EntityState entityState)
            {
                return (entityState.GetType(), StateForm.EntityFeed);
            }
            return (state.GetType(), StateForm.Default);
        }
        public void ResetSize()
        {
            dataSize.Values.Do(x => x.Reset());
        }

        public void PushTime(Type type)
        {
            if (!dataTime.TryGetValue(type, out var stateRep))
            {
                stateRep = new StateTimeRep(type);
                dataTime.Add(type, stateRep);
            }

            stateRep.timer.Reset();
            stateRep.timer.Start();
        }

        public void PushSize(Type type, StateForm form = StateForm.Default)
        {
            if (!dataSize.TryGetValue((type, form), out var stateRep))
            {
                stateRep = new StateSizeRep(type, form, currentlyWritingIn);
                dataSize.Add((type, form), stateRep);
            }
            currentlyWritingIn?.containClasses = true;
            currentlyWritingIn = stateRep;
            stateRep.quantity++;
        }

        public void PopTime(Type type)
        {
            if (!dataTime.TryGetValue(type, out var stateRed)) return;
            stateRed.ticksSpent = stateRed.timer.ElapsedTicks;
        }
        public void PopSize(Type type, long size, StateForm form = StateForm.Default)
        {
            if (!dataSize.TryGetValue((type, form), out var stateRed)) return;
            stateRed.bytesSpent += size;
            stateRed.inside?.bytesSpentFromChildrens += size;
            currentlyWritingIn = stateRed.inside;
        }

        public class StateSizeRep
        {
            public readonly Type type;
            public readonly Color color;
            public readonly StateSizeRep? inside;
            public readonly StateForm form;
            public string Name => form is StateForm.EntityFeed 
                ? "(FEED)" + type.Name
                : type.Name;

            public bool containClasses;
            public int quantity;
            public long bytesSpent;
            public long bytesSpentFromChildrens;
            public long TotalBytes => bytesSpent < bytesSpentFromChildrens
                ? 0
                : bytesSpent - bytesSpentFromChildrens;
            public void Reset()
            {
                quantity = 0;
                bytesSpent = 0;
                bytesSpentFromChildrens = 0;
            }
            public StateSizeRep(Type type, StateForm form = StateForm.Default, StateSizeRep? inside = null)
            {
                this.type = type;
                this.inside = inside;
                this.form = form;
                this.quantity = 1;
                this.color = new Color(Random.Range(0.2f, 0.8f), Random.Range(0.2f, 0.8f), Random.Range(0.2f, 0.8f));
            }
        }
        public class StateTimeRep
        {
            public readonly Type type;
            public readonly Color color;

            public readonly Stopwatch timer;

            public long ticksSpent;
            public StateTimeRep(Type type)
            {
                this.type = type;
                this.color = new Color(Random.Range(0.2f, 0.8f), Random.Range(0.2f, 0.8f), Random.Range(0.2f, 0.8f));
                this.timer = new();
            }
        }
    }
}
