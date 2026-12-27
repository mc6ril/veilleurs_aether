using Newtonsoft.Json;
using Veilleurs.Core;

namespace Veilleurs.Adapters
{
    public sealed class MessageCodec
    {
        public string Encode(GameAction action)
        {
            return JsonConvert.SerializeObject(action, GameJson.Settings);
        }

        public string Encode(GameUpdate update)
        {
            return JsonConvert.SerializeObject(update, GameJson.Settings);
        }

        public GameAction DecodeAction(string message)
        {
            return JsonConvert.DeserializeObject<GameAction>(message, GameJson.Settings);
        }

        public GameUpdate DecodeUpdate(string message)
        {
            return JsonConvert.DeserializeObject<GameUpdate>(message, GameJson.Settings);
        }
    }
}
