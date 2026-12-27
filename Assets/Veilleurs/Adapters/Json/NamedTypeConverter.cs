using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Veilleurs.Adapters
{
    internal sealed class NamedTypeConverter<TBase> : JsonConverter
    {
        private const string TypeProperty = "type";

        private readonly Dictionary<string, Type> _types;
        private readonly Dictionary<Type, string> _names;
        private readonly JsonSerializer _serializer;

        public NamedTypeConverter(string suffix, JsonSerializerSettings settings)
        {
            _types = typeof(TBase).Assembly.GetTypes()
                .Where(type => typeof(TBase).IsAssignableFrom(type) && !type.IsAbstract)
                .ToDictionary(type => type.Name.EndsWith(suffix, StringComparison.Ordinal)
                    ? type.Name.Substring(0, type.Name.Length - suffix.Length)
                    : type.Name);
            _names = _types.ToDictionary(pair => pair.Value, pair => pair.Key);
            _serializer = JsonSerializer.Create(settings);
        }

        public override bool CanConvert(Type objectType)
        {
            return typeof(TBase).IsAssignableFrom(objectType);
        }

        public override object ReadJson(JsonReader reader, Type objectType, object existingValue, JsonSerializer serializer)
        {
            JObject content = JObject.Load(reader);
            string name = (string)content[TypeProperty];
            if (name == null || !_types.TryGetValue(name, out Type type))
            {
                throw new JsonSerializationException("Type inconnu : " + (name ?? "absent") + " (" + reader.Path + ")");
            }

            content.Remove(TypeProperty);
            return content.ToObject(type, _serializer);
        }

        public override void WriteJson(JsonWriter writer, object value, JsonSerializer serializer)
        {
            JObject content = JObject.FromObject(value, _serializer);
            content.AddFirst(new JProperty(TypeProperty, _names[value.GetType()]));
            content.WriteTo(writer);
        }
    }
}
