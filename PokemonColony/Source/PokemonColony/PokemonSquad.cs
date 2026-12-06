using System;
using System.Collections.Generic;
using Verse;

namespace PokemonColony
{
    // 宝可梦编队：可创建多个编队，同一只宝可梦可以同时加入多个编队。
    // 采用环世界原生的“自由编组”思路，不再强制 6 人上限。
    public class PokemonSquad : IExposable
    {
        public string name = "第 1 编队";
        public List<int> memberIds = new List<int>();

        public PokemonSquad()
        {
        }

        public PokemonSquad(string name)
        {
            if (!string.IsNullOrEmpty(name)) this.name = name;
        }

        public void EnsureMembers()
        {
            if (this.memberIds == null) this.memberIds = new List<int>();
        }

        public bool Contains(int pawnId)
        {
            return this.memberIds != null && this.memberIds.Contains(pawnId);
        }

        public void Add(int pawnId)
        {
            this.EnsureMembers();
            if (!this.memberIds.Contains(pawnId)) this.memberIds.Add(pawnId);
        }

        public void Remove(int pawnId)
        {
            if (this.memberIds != null) this.memberIds.Remove(pawnId);
        }

        public void ReplacePawnId(int oldPawnId, int newPawnId)
        {
            if (this.memberIds == null) return;
            int idx = this.memberIds.IndexOf(oldPawnId);
            if (idx >= 0)
            {
                this.memberIds[idx] = newPawnId;
            }
        }

        public void ExposeData()
        {
            Scribe_Values.Look<string>(ref this.name, "pkcSquadName", "第 1 编队", false);
            Scribe_Collections.Look<int>(ref this.memberIds, "pkcSquadMembers", LookMode.Value);
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                this.EnsureMembers();
                if (string.IsNullOrEmpty(this.name)) this.name = "第 1 编队";
            }
        }
    }
}