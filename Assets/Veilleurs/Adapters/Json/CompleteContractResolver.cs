using System.Linq;
using System.Reflection;
using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;

namespace Veilleurs.Adapters
{
    internal sealed class CompleteContractResolver : DefaultContractResolver
    {
        public CompleteContractResolver()
        {
            NamingStrategy = new CamelCaseNamingStrategy(false, true);
        }

        protected override JsonProperty CreateProperty(MemberInfo member, MemberSerialization memberSerialization)
        {
            JsonProperty property = base.CreateProperty(member, memberSerialization);
            bool comesFromConstructor = member.DeclaringType.GetConstructors()
                .Any(constructor => constructor.GetParameters().Any(parameter => parameter.Name == member.Name));
            if (comesFromConstructor)
            {
                property.Required = Required.AllowNull;
            }

            return property;
        }
    }
}
