using System.Text.RegularExpressions;
using DaggerfallWorkshop;
using DaggerfallWorkshop.Game;
using DaggerfallWorkshop.Game.Guilds;
using DaggerfallWorkshop.Game.Questing;
using DaggerfallWorkshop.Utility;


namespace Game.Mods.QuestActionsExtension.Actions
{
    public class ExpelPlayerFrom : ActionTemplate
    {
        private int _factionID;
        private int _sayingID;

        public override string Pattern =>
            @"expel player from-faction-id (?<factionID>\d+)(?: saying (?<sayingID>\d+))?\s*$|" +
            @"expel player from (?<factionName>[a-zA-Z0-9'_.-]+)(?: saying (?<sayingID>\d+))?\s*$";

        public ExpelPlayerFrom(Quest parentQuest) : base(parentQuest)
        {
        }

        public override IQuestAction CreateNew(string source, Quest parentQuest)
        {
            Match match = Test(source);
            if (!match.Success) return null;

            int sayingID = match.Groups["sayingID"].Success ? Parser.ParseInt(match.Groups["sayingID"].Value) : 0;
            int factionID;

            if (match.Groups["factionID"].Success)
            {
                // Form with a faction ID: the faction must exist in the game's faction data
                factionID = Parser.ParseInt(match.Groups["factionID"].Value);
                if (!GameManager.Instance.PlayerEntity.FactionData.GetFactionData(factionID, out _))
                {
                    DaggerfallUnity.LogMessage($"Quest action 'expel player from-faction-id': unknown faction ID {factionID}", true);
                    return null;
                }
            }
            else
            {
                // Form with a name: the name must be in the Quests-Factions.txt table. The last column (p3) is the faction ID.
                string factionName = match.Groups["factionName"].Value;
                Table factionsTable = QuestMachine.Instance.FactionsTable;
                if (!factionsTable.HasValue(factionName))
                {
                    DaggerfallUnity.LogMessage($"Quest action 'expel player from': unknown faction name {factionName}", true);
                    return null;
                }

                factionID = Parser.ParseInt(factionsTable.GetValue("p3", factionName));
            }

            return new ExpelPlayerFrom(parentQuest)
            {
                _factionID = factionID,
                _sayingID = sayingID,
            };
        }

        // Runs once when the task that holds this action is set
        public override void Update(Task _)
        {
            var guildManager = GameManager.Instance.GuildManager;

            // Finds the guild of this faction. For temples and knightly orders it also checks that the player
            // belongs to this exact deity or order. If the player is not a member, this is a "non-member" guild.
            IGuild guild = guildManager.GetGuild(_factionID);

            // Not a member: this is not an error, so do nothing (no message either)
            if (guild.IsMember())
            {
                // The same two steps the game does when it expels a player
                guild.Rank = -1;
                guildManager.RemoveMembership(guild);

                if (_sayingID > 0)
                {
                    ParentQuest.ShowMessagePopup(_sayingID);
                }
            }

            SetComplete();
        }

        #region Serialization

        [FullSerializer.fsObject("v1")]
        public struct SaveDataV1
        {
            public int FactionID;
            public int SayingID;
        }

        public override object GetSaveData()
        {
            return new SaveDataV1
            {
                FactionID = _factionID,
                SayingID = _sayingID,
            };
        }

        public override void RestoreSaveData(object dataIn)
        {
            if (dataIn == null) return;

            var data = (SaveDataV1)dataIn;
            _factionID = data.FactionID;
            _sayingID = data.SayingID;
        }

        #endregion
    }
}
