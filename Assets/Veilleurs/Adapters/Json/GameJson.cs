using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using Veilleurs.Core;

namespace Veilleurs.Adapters
{
    internal static class GameJson
    {
        public static readonly JsonSerializerSettings Settings = CreateSettings();

        private static JsonSerializerSettings CreateSettings()
        {
            JsonSerializerSettings settings = CreatePlainSettings();
            settings.Converters.Add(new NamedTypeConverter<GameAction>(string.Empty, CreatePlainSettings()));
            settings.Converters.Add(new NamedTypeConverter<Fact>(string.Empty, CreatePlainSettings()));
            settings.Converters.Add(new NamedTypeConverter<Trigger>("Trigger", CreatePlainSettings()));
            settings.Converters.Add(new NamedTypeConverter<Effect>(string.Empty, CreatePlainSettings()));
            return settings;
        }

        private static JsonSerializerSettings CreatePlainSettings()
        {
            JsonSerializerSettings settings = new JsonSerializerSettings
            {
                ContractResolver = new CompleteContractResolver(),
                MissingMemberHandling = MissingMemberHandling.Error,
                ObjectCreationHandling = ObjectCreationHandling.Replace,
                TypeNameHandling = TypeNameHandling.None
            };
            settings.Converters.Add(new StringEnumConverter { AllowIntegerValues = false });
            return settings;
        }
    }
}
