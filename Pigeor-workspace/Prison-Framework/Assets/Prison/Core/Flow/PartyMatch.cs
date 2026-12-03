using System;

namespace Prison.Core
{
    public sealed class PartyPlayer
    {
        public int Id { get; }
        public int Score { get; internal set; }
        public int Coins { get; internal set; }
        internal PartyPlayer(int id) { Id = id; }
    }

    // A match owns players and economy. RoundSession owns only one attempt's phase.
    public sealed class PartyMatch : IDisposable
    {
        private readonly MessageBus bus;
        private readonly IDisposable resultSubscription;
        private readonly int startingCoins, roundIncome, goalScore;
        private readonly PartyPlayer[] players = { new PartyPlayer(1), new PartyPlayer(2) };
        public RoundSession Round { get; private set; }
        public int RoundNumber { get; private set; } = 1;
        public bool TapePurchased{get;private set;}
        public bool TapeUsed{get;private set;}
        public PartyPlayer Player(int id)
        { if (id < 1 || id > 2) throw new ArgumentOutOfRangeException(nameof(id)); return players[id - 1]; }
        public PartyMatch(MessageBus bus, int startingCoins = 10, int roundIncome = 2, int goalScore = 1)
        {
            this.bus = bus ?? throw new ArgumentNullException(nameof(bus));
            this.startingCoins = Math.Max(0, startingCoins); this.roundIncome = Math.Max(0, roundIncome); this.goalScore = Math.Max(0, goalScore);
            resultSubscription = bus.Subscribe<AttemptResult>(OnResult);
            NewMatch();
        }
        public void NewMatch()
        {
            Round?.Dispose(); Round = new RoundSession(bus, new SandboxRoundRule()); RoundNumber = 1;
            TapePurchased=TapeUsed=false;
            foreach (var player in players) { player.Score = 0; player.Coins = startingCoins; }
            bus.Publish(new PhaseChanged(RoundPhase.MainMenu));
        }
        private void OnResult(AttemptResult result)
        {
            if (result.Outcome == AttemptOutcome.Arrived) Player(result.Runner).Score += goalScore;
            foreach (var player in players) player.Coins += roundIncome;
        }
        public bool NextRound()
        {
            if (Round.Phase != RoundPhase.Result) return false;
            RoundNumber++;
            TapePurchased=TapeUsed=false;
            return Round.SwapRoles();
        }
        public bool CanBuy(int playerId, int cost)
        { return cost >= 0 && Round.Phase == RoundPhase.Build && playerId == Round.Trapper && Player(playerId).Coins >= cost; }
        public bool TryBuy(int playerId, int cost)
        { if (!CanBuy(playerId, cost)) return false; Player(playerId).Coins -= cost; return true; }
        public bool TryBuyTape(int cost)
        {
            if(cost<0||Round.Phase!=RoundPhase.Build||TapePurchased||Player(Round.Runner).Coins<cost)return false;
            Player(Round.Runner).Coins-=cost;TapePurchased=true;return true;
        }
        public bool TryUseTape()
        {if(Round.Phase!=RoundPhase.Build||!TapePurchased||TapeUsed)return false;TapeUsed=true;return true;}
        public void Dispose() { resultSubscription.Dispose(); Round.Dispose(); }
    }
}
