using System;
namespace Prison.Core
{
    public sealed class BuildTurn
    {
        private readonly bool[] confirmed=new bool[2];
        public float Remaining{get;private set;}
        public int ConfirmedCount=>(confirmed[0]?1:0)+(confirmed[1]?1:0);
        public bool Complete=>ConfirmedCount==2||Remaining<=0;
        public bool HasConfirmed(int player)=>player>=1&&player<=2&&confirmed[player-1];
        public void Reset(float seconds){Remaining=Math.Max(1,seconds);confirmed[0]=confirmed[1]=false;}
        public bool Confirm(int player){if(player<1||player>2||HasConfirmed(player)||Complete)return false;confirmed[player-1]=true;return true;}
        public void Tick(float seconds){if(seconds>0&&!float.IsNaN(seconds))Remaining=Math.Max(0,Remaining-seconds);}
    }
}
