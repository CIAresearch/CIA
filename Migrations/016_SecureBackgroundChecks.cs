using Rock.Plugin;

namespace CIAResearch.Migrations
{
    [MigrationNumber( 16, "1.14.0" )]
    public class SecureBackgroundChecks : Migration
    {
        public override void Up()
        {
            // Update the shipped query and retain locally customized report settings.
            Sql( @"
                UPDATE av
                SET av.[Value] = N'SELECT  p.Id,  REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(CONVERT(nvarchar(max), p.LastName), N''&'', N''&amp;''), N''<'', N''&lt;''), N''>'', N''&gt;''), NCHAR(34), N''&quot;''), NCHAR(39), N''&#39;'') AS [LastName],  REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(CONVERT(nvarchar(max), p.FirstName), N''&'', N''&amp;''), N''<'', N''&lt;''), N''>'', N''&gt;''), NCHAR(34), N''&quot;''), NCHAR(39), N''&#39;'') AS [FirstName],  avDate.ValueAsDateTime AS [LastClearedDate],  CAST (CASE    WHEN COUNT(gm.Id) > 0 THEN 1   Else 0  END AS bit) AS [InServingGroup] FROM PERSON P JOIN [AttributeValue] avDate ON avDate.EntityId = p.Id AND  avDate.AttributeId = (SELECT [Id] FROM [Attribute] WHERE [Guid] = ''3DAFF000-7F74-47D7-8CB0-E4A4E6C81F5F'') JOIN [AttributeValue] avResult ON avResult.EntityId = p.Id AND avResult.AttributeId = (SELECT [Id] FROM [Attribute] WHERE [Guid] = ''44490089-E02C-4E54-A456-454845ABBC9D'') LEFT JOIN [GroupMember] gm ON gm.PersonId = p.Id   AND gm.GroupMemberStatus = 1 and gm.IsArchived != 1   AND gm.GroupTypeId IN (SELECT Id FROM [GroupType] WHERE [GroupTypePurposeValueId] IN (SELECT [Id] FROM [DefinedValue] WHERE [Guid] = ''36A554CE-7815-41B9-A435-93F3D52A2828'')) WHERE  avResult.Value = ''Pass'' GROUP BY  p.Id, p.LastName, p.FirstName, avDate.ValueAsDateTime'
                FROM [AttributeValue] av
                INNER JOIN [Block] b ON b.[Id] = av.[EntityId]
                INNER JOIN [Attribute] a ON a.[Id] = av.[AttributeId]
                WHERE b.[Guid] = '717DEDAD-9C45-4979-B7D3-B555A26DA224'
                  AND a.[Guid] = '71C8BA4E-8EF2-416B-BFE9-D1D88D9AA356'
                  AND av.[Value] = N'SELECT  p.Id,  p.LastName,  p.FirstName,  avDate.ValueAsDateTime AS [LastClearedDate],  CAST (CASE    WHEN COUNT(gm.Id) > 0 THEN 1   Else 0  END AS bit) AS [InServingGroup] FROM PERSON P JOIN [AttributeValue] avDate ON avDate.EntityId = p.Id AND  avDate.AttributeId = (SELECT [Id] FROM [Attribute] WHERE [Guid] = ''3DAFF000-7F74-47D7-8CB0-E4A4E6C81F5F'') JOIN [AttributeValue] avResult ON avResult.EntityId = p.Id AND avResult.AttributeId = (SELECT [Id] FROM [Attribute] WHERE [Guid] = ''44490089-E02C-4E54-A456-454845ABBC9D'') LEFT JOIN [GroupMember] gm ON gm.PersonId = p.Id   AND gm.GroupMemberStatus = 1 and gm.IsArchived != 1   AND gm.GroupTypeId IN (SELECT Id FROM [GroupType] WHERE [GroupTypePurposeValueId] IN (SELECT [Id] FROM [DefinedValue] WHERE [Guid] = ''36A554CE-7815-41B9-A435-93F3D52A2828'')) WHERE  avResult.Value = ''Pass'' GROUP BY  p.Id, p.LastName, p.FirstName, avDate.ValueAsDateTime';" );

            AddDefaultSecurity( "Rock.Model.WorkflowType", "WorkflowType", "63947DA6-427C-4800-9AA4-8CEFAA1264E5", "View",
                "5805304f-c018-5a08-a7ec-4535df7185f9", "0f7e1840-febc-5a8d-b521-bc687f7995c2", "ec669268-d311-5761-9254-9be3eb203057" );
            AddDefaultSecurity( "Rock.Model.WorkflowType", "WorkflowType", "63947DA6-427C-4800-9AA4-8CEFAA1264E5", "ViewList",
                "478ed77b-1005-55da-ba9b-4b7014fd3724", "2402f447-55c1-507c-8395-b51385a18b1c", "0ac0df65-d8cb-5528-bfad-271ee0b60d4f" );
            AddDefaultSecurity( "Rock.Model.WorkflowType", "WorkflowType", "63947DA6-427C-4800-9AA4-8CEFAA1264E5", "Edit",
                "7fb2fe3c-90b4-59c1-a9bf-50dc04e1b10d", "c7a80794-09c4-53ab-b06b-347597edb9ab", "33742c25-534d-57a1-b7bc-bb17a1e800ed" );
            AddDefaultSecurity( "Rock.Model.WorkflowType", "WorkflowType", "63947DA6-427C-4800-9AA4-8CEFAA1264E5", "Administrate",
                "3713130a-06ed-53d3-8e90-96ba3205fc25", "261d5d23-864a-5687-8c4f-91b516ceccee", "9de5f22b-c33f-569d-a976-9cb443f60e1b" );
            AddDefaultSecurity( "Rock.Model.WorkflowType", "WorkflowType", "144F2D19-6B01-46D9-9123-A9688EFEB40C", "View",
                "4e14c00e-06fb-57d0-b633-8c5054414c76", "d269e407-f151-5344-8f38-1f70b94bf74f", "137804c6-c5f5-537b-84c3-0b1a8505bb36" );
            AddDefaultSecurity( "Rock.Model.WorkflowType", "WorkflowType", "144F2D19-6B01-46D9-9123-A9688EFEB40C", "ViewList",
                "41825699-4469-5c76-9549-220a2df192f2", "1d2b3682-e21e-5709-8446-a412dd9a5ffe", "812de947-4b27-583f-aea7-760576c85d12" );
            AddDefaultSecurity( "Rock.Model.WorkflowType", "WorkflowType", "144F2D19-6B01-46D9-9123-A9688EFEB40C", "Edit",
                "d4fbe838-70fe-55eb-a0fb-cc1148570e93", "9131c6cf-cdfe-569a-9390-b0b0519c1c20", "5eae8f61-4bfb-5a3e-a10c-d3613eb2c713" );
            AddDefaultSecurity( "Rock.Model.WorkflowType", "WorkflowType", "144F2D19-6B01-46D9-9123-A9688EFEB40C", "Administrate",
                "f0fd93e1-adb3-5391-9779-024f6f48bcdc", "09d20664-23d9-5be8-aa49-3dd8bbf2722b", "216357e2-04fb-5803-85d5-b8e954e14915" );
            AddDefaultSecurity( "Rock.Model.Attribute", "Attribute", "D0852AFF-8DD8-4F44-8218-D1342A39FF64", "Edit",
                "e52fdbdf-fda8-5082-ba77-7287e8c68d81", "102758ae-058f-5fbe-8a64-1fbb620a7553", "8bff5495-d285-5b72-a323-9887a34a22a7" );
        }

        private void AddDefaultSecurity( string entityType, string table, string entityGuid, string action,
            string adminAuthGuid, string securityAuthGuid, string denyAuthGuid )
        {
            // These inputs are fixed migration constants. Existing explicit rules take precedence.
            Sql( $@"
                DECLARE @EntityTypeId int = (SELECT [Id] FROM [EntityType] WHERE [Name] = '{entityType}');
                DECLARE @EntityId int = (SELECT [Id] FROM [{table}] WHERE [Guid] = '{entityGuid}');
                DECLARE @AdminId int = (SELECT [Id] FROM [Group] WHERE [Guid] = '628C51A8-4613-43ED-A18D-4A6FB999273E');
                DECLARE @SecurityId int = (SELECT [Id] FROM [Group] WHERE [Guid] = '32E80B6C-A1EB-40FD-BEC3-E11DE8FF75AB');
                IF @EntityTypeId IS NOT NULL AND @EntityId IS NOT NULL AND @AdminId IS NOT NULL
                   AND NOT EXISTS (SELECT 1 FROM [Auth] WHERE [EntityTypeId] = @EntityTypeId
                       AND [EntityId] = @EntityId AND [Action] = '{action}')
                BEGIN
                    INSERT [Auth] ([EntityTypeId], [EntityId], [Order], [Action], [AllowOrDeny], [SpecialRole], [GroupId], [Guid])
                    VALUES (@EntityTypeId, @EntityId, 0, '{action}', 'A', {( int ) Rock.Model.SpecialRole.None}, @AdminId, '{adminAuthGuid}');

                    IF @SecurityId IS NOT NULL
                        INSERT [Auth] ([EntityTypeId], [EntityId], [Order], [Action], [AllowOrDeny], [SpecialRole], [GroupId], [Guid])
                        VALUES (@EntityTypeId, @EntityId, 1, '{action}', 'A', {( int ) Rock.Model.SpecialRole.None}, @SecurityId, '{securityAuthGuid}');

                    INSERT [Auth] ([EntityTypeId], [EntityId], [Order], [Action], [AllowOrDeny], [SpecialRole], [Guid])
                    VALUES (@EntityTypeId, @EntityId, 2, '{action}', 'D', {( int ) Rock.Model.SpecialRole.AllUsers}, '{denyAuthGuid}');
                END;" );
        }

        public override void Down()
        {
            // Keep the output encoding on downgrade. Remove only this migration's default security rows.
            Sql( @"DELETE FROM [Auth] WHERE [Guid] IN (
                '5805304f-c018-5a08-a7ec-4535df7185f9',
                '0f7e1840-febc-5a8d-b521-bc687f7995c2',
                'ec669268-d311-5761-9254-9be3eb203057',
                '478ed77b-1005-55da-ba9b-4b7014fd3724',
                '2402f447-55c1-507c-8395-b51385a18b1c',
                '0ac0df65-d8cb-5528-bfad-271ee0b60d4f',
                '7fb2fe3c-90b4-59c1-a9bf-50dc04e1b10d',
                'c7a80794-09c4-53ab-b06b-347597edb9ab',
                '33742c25-534d-57a1-b7bc-bb17a1e800ed',
                '3713130a-06ed-53d3-8e90-96ba3205fc25',
                '261d5d23-864a-5687-8c4f-91b516ceccee',
                '9de5f22b-c33f-569d-a976-9cb443f60e1b',
                '4e14c00e-06fb-57d0-b633-8c5054414c76',
                'd269e407-f151-5344-8f38-1f70b94bf74f',
                '137804c6-c5f5-537b-84c3-0b1a8505bb36',
                '41825699-4469-5c76-9549-220a2df192f2',
                '1d2b3682-e21e-5709-8446-a412dd9a5ffe',
                '812de947-4b27-583f-aea7-760576c85d12',
                'd4fbe838-70fe-55eb-a0fb-cc1148570e93',
                '9131c6cf-cdfe-569a-9390-b0b0519c1c20',
                '5eae8f61-4bfb-5a3e-a10c-d3613eb2c713',
                'f0fd93e1-adb3-5391-9779-024f6f48bcdc',
                '09d20664-23d9-5be8-aa49-3dd8bbf2722b',
                '216357e2-04fb-5803-85d5-b8e954e14915',
                'e52fdbdf-fda8-5082-ba77-7287e8c68d81',
                '102758ae-058f-5fbe-8a64-1fbb620a7553',
                '8bff5495-d285-5b72-a323-9887a34a22a7');" );
        }
    }
}
