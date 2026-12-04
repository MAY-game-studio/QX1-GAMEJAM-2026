using System;
using System.Collections.Generic;
using UnityEngine;

namespace Prison.Runtime
{
    public sealed class TrapShop
    {
        private readonly TrapDefinition[] pool;
        private readonly int slots;
        private readonly Func<int,int> randomIndex;
        private TrapDefinition[] offers=new TrapDefinition[0];
        private int round;
        public IReadOnlyList<TrapDefinition> Offers=>offers;
        public int Revision{get;private set;}
        public bool ChoiceTaken{get;private set;}
        public bool Choose(TrapDefinition definition){if(ChoiceTaken||Array.IndexOf(offers,definition)<0)return false;ChoiceTaken=true;Revision++;return true;}
        public bool HasPool=>pool.Length>0;
        public TrapShop(TrapDefinition[] pool,int slots,Func<int,int> randomIndex=null)
        {this.pool=Array.FindAll(pool??new TrapDefinition[0],d=>d!=null&&d.prefab!=null);this.slots=Mathf.Clamp(slots,1,3);this.randomIndex=randomIndex??(count=>UnityEngine.Random.Range(0,count));}
        public void Reset(){ChoiceTaken=false;round=0;offers=new TrapDefinition[0];Revision++;}
        public void EnsureRound(int number){if(number==round&&offers.Length>0)return;round=number;Draw();}
        public void Draw()
        {
            ChoiceTaken=false;
            if(!HasPool){offers=new TrapDefinition[0];Revision++;return;}
            var next=new TrapDefinition[slots];
            for(int i=0;i<slots;i++)next[i]=pool[Mathf.Clamp(randomIndex(pool.Length),0,pool.Length-1)];
            offers=next;Revision++;
        }
    }
}
