using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Rock.Data;
using Rock.Model;
using Rock.Security;
using Rock.Web.Cache;

namespace CIAResearch.Utilities
{
    internal static class AttributeUtilities
    {
        internal static List<AttributeValue> GetSettings( RockContext rockContext )
        {
            var entityType = EntityTypeCache.Get( typeof( CIAResearch ) );
            if ( entityType != null )
            {
                var service = new AttributeValueService( rockContext );
                return service.Queryable( "Attribute" )
                    .Where( v => v.Attribute.EntityTypeId == entityType.Id )
                    .ToList();
            }

            return null;
        }

        internal static string GetSettingValue( List<AttributeValue> values, string key, bool encryptedValue = false )
        {
            var value = values?.FirstOrDefault( setting => setting.AttributeKey == key )?.Value;
            if ( encryptedValue && !string.IsNullOrWhiteSpace( value ) )
            {
                try
                {
                    var decrypted = Encryption.DecryptString( value );
                    if ( string.IsNullOrWhiteSpace( decrypted ) || decrypted == value )
                    {
                        throw new InvalidOperationException();
                    }
                    return decrypted;
                }
                catch ( Exception )
                {
                    throw new InvalidOperationException( "The saved CIA password could not be decrypted. Re-enter it in CIA Settings." );
                }
            }

            return value;
        }
    }
}
