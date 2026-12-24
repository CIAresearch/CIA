using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Reflection;
using System.Web;
using System.Web.UI;

using Rock;
using Rock.Checkr.Constants;
using Rock.Data;
using Rock.Migrations;
using Rock.Model;
using Rock.Web;
using Rock.Web.Cache;
using Rock.Web.UI.Controls;
using Rock.Security;
using Rock.SystemKey;
using CIAResearch.Helpers;
using CIAResearch;

namespace com_ciaresearch.Blocks.BackgroundCheck
{
    [DisplayName( "CIA Settings" )]
    [Category( "CIA" )]
    [Description( "Block for updating the settings used by the CIA integration." )]

    public partial class CIAResearchSettings : Rock.Web.UI.RockBlock
    {
        #region Control Methods

        /// <summary>
        /// Raises the <see cref="E:System.Web.UI.Control.Load" /> event.
        /// </summary>
        /// <param name="e">The <see cref="T:System.EventArgs" /> object that contains the event data.</param>
        protected override void OnLoad( EventArgs e )
        {
            base.OnLoad( e );

            if ( !Page.IsPostBack )
            {
                ShowDetail();
            }
        }

        #endregion

        private bool CanManageSettings => IsUserAuthorized( Authorization.ADMINISTRATE );

        protected override void OnPreRender( EventArgs e )
        {
            base.OnPreRender( e );

            var ciaAssembly = typeof( CIAResearch.CIAResearch ).Assembly;
            lPluginVersion.Text = ciaAssembly.GetCustomAttribute<AssemblyFileVersionAttribute>()?.Version ?? "Unavailable";

            btnEdit.Visible &= CanManageSettings;
            btnDefault.Visible &= CanManageSettings;
            btnShowNew.Visible &= CanManageSettings;
            btnShowEdit.Visible &= CanManageSettings;
            pnlToken.Visible &= CanManageSettings;
            pnlNew.Visible &= CanManageSettings;
            lbRefresh.Visible &= CanManageSettings;
            tbPassword.Text = string.Empty;
            tbNewPassword.Text = string.Empty;
            tbNewPassword2.Text = string.Empty;
        }

        #region Events
        /// <summary>
        /// Handles the Click event of the btnEdit control.
        /// </summary>
        /// <param name="sender">The source of the event.</param>
        /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
        protected void btnEdit_Click( object sender, EventArgs e )
        {
            if ( !CanManageSettings )
            {
                return;
            }

            nbNotification.Visible = false;
            pnlToken.Visible = true;
            pnlPackages.Visible = false;
            HideSecondaryBlocks( true );
        }

        /// <summary>
        /// Handles the Click event of the btnSave control.
        /// </summary>
        /// <param name="sender">The source of the event.</param>
        /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
        protected void btnSave_Click( object sender, EventArgs e )
        {
            if ( !CanManageSettings )
            {
                return;
            }

            using ( var rockContext = new RockContext() )
            {
                var settings = GetSettings( rockContext );
                var password = tbPassword.Text;
                if ( !string.IsNullOrWhiteSpace( password ) )
                {
                    string encryptedPassword;
                    try
                    {
                        encryptedPassword = Encryption.EncryptString( password );
                        if ( string.IsNullOrWhiteSpace( encryptedPassword ) || encryptedPassword == password )
                        {
                            throw new InvalidOperationException( "CIA password encryption did not produce ciphertext." );
                        }
                    }
                    catch ( Exception )
                    {
                        nbValidate.Visible = true;
                        nbValidate.NotificationBoxType = NotificationBoxType.Warning;
                        nbValidate.Text = "The CIA password could not be encrypted. Settings were not saved.";
                        return;
                    }

                    SetSettingValue( rockContext, settings, "Password", encryptedPassword );
                }
                else if ( GetSettingValue( settings, "Password" ).IsNullOrWhiteSpace() )
                {
                    nbValidate.Visible = true;
                    nbValidate.NotificationBoxType = NotificationBoxType.Warning;
                    nbValidate.Text = "Enter the CIA account password before saving.";
                    return;
                }

                SetSettingValue( rockContext, settings, "UserName", tbUserName.Text );
                SetSettingValue( rockContext, settings, "ClientName", tbClientName.Text );
                SetSettingValue( rockContext, settings, "BranchName", tbBranchName.Text );
                SetSettingValue( rockContext, settings, "ClientContact", tbClientContact.Text );
                SetSettingValue( rockContext, settings, "ClientContactEmail", tbClientContactEmail.Text );

                var cancelAfter = tbCancelAfter.Text;
                if ( cancelAfter.AsInteger() < 1 )
                {
                    cancelAfter = "30";
                }

                SetSettingValue( rockContext, settings, "ExpirationDays", cancelAfter );


                rockContext.SaveChanges();

                BackgroundCheckContainer.Instance.Refresh();
            }

            pnlToken.Visible = false;
            pnlPackages.Visible = true;
            HideSecondaryBlocks( false );
            RefreshPackages();
            ShowDetail();
        }

        /// <summary>
        /// Handles the Click event of the btnDefault control.
        /// </summary>
        /// <param name="sender">The source of the event.</param>
        /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
        protected void btnDefault_Click( object sender, EventArgs e )
        {
            if ( !CanManageSettings )
            {
                return;
            }

            using ( var credentialContext = new RockContext() )
            {
                if ( GetSettingValue( GetSettings( credentialContext ), "Password" ).IsNullOrWhiteSpace() )
                {
                    nbNotification.Visible = true;
                    nbNotification.Text = "Save CIA credentials before enabling the provider.";
                    return;
                }
            }

            RockContext rockContext = new RockContext();
            BlockService blockService = new BlockService( rockContext );

            var bioBlockGuids = new List<Guid>()
            {
                Rock.SystemGuid.Block.BIO.AsGuid(), // <=v13
                new Guid("1e6af671-9c1a-4c6c-8156-36b6d7589f34") // >=v14
            };

            foreach ( var blockGuid in bioBlockGuids )
            {

                var bioBlock = blockService.Get( blockGuid );
                if ( bioBlock == null )
                {
                    var errorMessage = string.Format( "Stock Bio block ({0}) is missing.", Rock.SystemGuid.Block.BIO );
                    ExceptionLogService.LogException( new Exception( errorMessage ) );
                }
                else
                {
                    bioBlock.LoadAttributes();
                    List<Guid> workflowActionGuidList = bioBlock.GetAttributeValues( "WorkflowActions" ).AsGuidList();
                    if ( workflowActionGuidList == null || workflowActionGuidList.Count == 0 )
                    {
                        // Add CIA Research to Bio Workflow Actions
                        bioBlock.SetAttributeValue( "WorkflowActions", CIAResearch.Utilities.Constants.WORKFLOW_TYPE );
                    }
                    else
                    {
                        Guid guid = CIAResearch.Utilities.Constants.WORKFLOW_TYPE.AsGuid();
                        if ( !workflowActionGuidList.Any( w => w == guid ) )
                        {
                            // Add CIA Research to Bio Workflow Actions
                            workflowActionGuidList.Add( guid );
                        }

                        // Remove PMM from Bio Workflow Actions
                        guid = Rock.SystemGuid.WorkflowType.PROTECTMYMINISTRY.AsGuid();
                        workflowActionGuidList.RemoveAll( w => w == guid );
                        bioBlock.SetAttributeValue( "WorkflowActions", workflowActionGuidList.AsDelimited( "," ) );

                        // Remove Checkr from Bio Workflow Actions
                        guid = CheckrSystemGuid.CHECKR_WORKFLOW_TYPE.AsGuid();
                        workflowActionGuidList.RemoveAll( w => w == guid );
                        bioBlock.SetAttributeValue( "WorkflowActions", workflowActionGuidList.AsDelimited( "," ) );
                    }

                    bioBlock.SaveAttributeValue( "WorkflowActions" );
                }
            }

            string typeName = ( typeof( CIAResearch.CIAResearch ).FullName );
            var component = BackgroundCheckContainer.Instance.Components.Values.FirstOrDefault( c => c.Value.TypeName == typeName );
            component.Value.SetAttributeValue( "Active", "True" );
            component.Value.SaveAttributeValue( "Active" );
            // Set as the default provider in the system setting
            SystemSettings.SetValue( Rock.SystemKey.SystemSetting.DEFAULT_BACKGROUND_CHECK_PROVIDER, typeName );
            RefreshPackages();
            ShowDetail();
        }

        private void RefreshPackages()
        {
            try
            {
                var component = ( CIAResearch.CIAResearch ) BackgroundCheckContainer.GetComponent( typeof( CIAResearch.CIAResearch ).FullName );
                if ( component != null )
                {
                    component.RefreshPackages();
                }
            }
            catch ( Exception ex )
            {
                LogException( ex );
                nbNotification.Visible = true;
                nbNotification.Text = "There was an error refreshing packages. See the Rock exception log.";
            }
        }
        #endregion

        #region Internal Methods

        /// <summary>
        /// Display the packages.
        /// </summary>
        private void DisplayPackages()
        {
            using ( var rockContext = new RockContext() )
            {
                var packages = new DefinedValueService( rockContext )
                    .GetByDefinedTypeGuid( CIAResearch.Utilities.Constants.DEFINED_TYPE.AsGuid() )
                    .Select( v => v.Value )
                    .ToList();

                lPackages.Text = string.Join( "<br/>", packages.Select( package => HttpUtility.HtmlEncode( package ) ) );
            }
        }

        private bool IsActive()
        {
            string typeName = ( typeof( CIAResearch.CIAResearch ).FullName );
            var component = BackgroundCheckContainer.Instance.Components.Values.FirstOrDefault( c => c.Value.TypeName == typeName );
            return component.Value.GetAttributeValue( "Active" ).AsBoolean();
        }

        private bool IsDefaultProvider()
        {
            string providerTypeName = ( typeof( CIAResearch.CIAResearch ) ).FullName;
            string defaultProvider = Rock.Web.SystemSettings.GetValue( SystemSetting.DEFAULT_BACKGROUND_CHECK_PROVIDER ) ?? string.Empty;
            return providerTypeName == defaultProvider;
        }

        /// <summary>
        /// Shows the detail.
        /// </summary>
        private void ShowDetail()
        {
            if ( !IsDefaultProvider() || !IsActive() )
            {
                btnDefault.Visible = true;
            }
            else
            {
                btnDefault.Visible = false;
            }

            nbValidate.Visible = false;

            string userName = null;
            string password = null;
            string clientName = null;
            string branchName = null;
            string clientContact = null;
            string clientContactEmail = null;
            string cancelAfter = null;
            using ( RockContext rockContext = new RockContext() )
            {
                var settings = GetSettings( rockContext );
                if ( settings != null )
                {
                    userName = GetSettingValue( settings, "UserName" );
                    password = GetSettingValue( settings, "Password" );
                    clientName = GetSettingValue( settings, "ClientName" );
                    branchName = GetSettingValue( settings, "BranchName" );
                    clientContact = GetSettingValue( settings, "ClientContact" );
                    clientContactEmail = GetSettingValue( settings, "ClientContactEmail" );
                    cancelAfter = GetSettingValue( settings, "ExpirationDays" );
                }
            }

            if ( cancelAfter.AsInteger() < 1 )
            {
                cancelAfter = "30";
            }

            if ( password.IsNullOrWhiteSpace() )
            {
                btnDefault.Visible = false;
                pnlToken.Visible = true;
                pnlPackages.Visible = false;
                HideSecondaryBlocks( true );
            }
            else
            {
                if ( IsActive() )
                {
                    pnlPackages.Enabled = true;
                }
                else
                {
                    pnlPackages.Enabled = false;
                }

                tbUserName.Text = userName;
                tbClientName.Text = clientName;
                tbBranchName.Text = branchName;
                tbClientContact.Text = clientContact;
                tbClientContactEmail.Text = clientContactEmail;
                tbCancelAfter.Text = cancelAfter;

                lViewColumnLeft.Text = new DescriptionList()
                    .Add( "UserName", HttpUtility.HtmlEncode( userName ) )
                    .Add( "Client Name", HttpUtility.HtmlEncode( clientName ) )
                    .Add( "Client ID", HttpUtility.HtmlEncode( clientName + "_" + branchName ) )
                    .Add( "Branch Name", HttpUtility.HtmlEncode( branchName ) )
                    .Add( "Client Contact", HttpUtility.HtmlEncode( clientContact ) )
                    .Add( "Client Contact Email", HttpUtility.HtmlEncode( clientContactEmail ) )
                    .Add( "Expiration Days", HttpUtility.HtmlEncode( cancelAfter ) )
                    .Html;
                DisplayPackages();
            }
        }

        /// <summary>
        /// Gets the settings.
        /// </summary>
        /// <param name="rockContext">The rock context.</param>
        /// <returns></returns>
        private List<AttributeValue> GetSettings( RockContext rockContext )
        {
            var entityType = EntityTypeCache.Get( typeof( CIAResearch.CIAResearch ) );
            if ( entityType != null )
            {
                var service = new AttributeValueService( rockContext );
                return service.Queryable( "Attribute" )
                    .Where( v => v.Attribute.EntityTypeId == entityType.Id )
                    .ToList();
            }

            return null;
        }

        /// <summary>
        /// Gets the setting value.
        /// </summary>
        /// <param name="values">The values.</param>
        /// <param name="key">The key.</param>
        /// <returns></returns>
        private string GetSettingValue( List<AttributeValue> values, string key )
        {
            return values?.FirstOrDefault( value => value.AttributeKey == key )?.Value;
        }

        /// <summary>
        /// Sets the setting value.
        /// </summary>
        /// <param name="rockContext">The rock context.</param>
        /// <param name="values">The values.</param>
        /// <param name="key">The key.</param>
        /// <param name="value">The value.</param>
        private void SetSettingValue( RockContext rockContext, List<AttributeValue> values, string key, string value )
        {
            var attributeValue = values
                .Where( v => v.AttributeKey == key )
                .FirstOrDefault();
            if ( attributeValue != null )
            {
                attributeValue.Value = value;
            }
            else
            {
                var entityType = EntityTypeCache.Get( typeof( CIAResearch.CIAResearch ) );
                if ( entityType != null )
                {
                    var attribute = new AttributeService( rockContext )
                        .Queryable()
                        .Where( a =>
                            a.EntityTypeId == entityType.Id &&
                            a.Key == key
                        )
                        .FirstOrDefault();

                    if ( attribute != null )
                    {
                        attributeValue = new AttributeValue();
                        new AttributeValueService( rockContext ).Add( attributeValue );
                        attributeValue.AttributeId = attribute.Id;
                        attributeValue.Value = value;
                        attributeValue.EntityId = 0;
                    }
                }
            }
        }

        #endregion

        protected void btnValidate_Click( object sender, EventArgs e )
        {
            if ( !CanManageSettings )
            {
                return;
            }

            var client = new Client
            {
                BranchName = tbBranchName.Text,
                ClientContact = tbClientContact.Text,
                ClientContactEmail = tbClientContactEmail.Text,
                ClientName = tbClientName.Text
            };
            var password = tbPassword.Text;
            if ( string.IsNullOrWhiteSpace( password ) )
            {
                try
                {
                    using ( var rockContext = new RockContext() )
                    {
                        var saved = GetSettingValue( GetSettings( rockContext ), "Password" );
                        password = string.IsNullOrWhiteSpace( saved ) ? null : Encryption.DecryptString( saved );
                        if ( string.IsNullOrWhiteSpace( password ) || password == saved )
                        {
                            throw new InvalidOperationException();
                        }
                    }
                }
                catch ( Exception )
                {
                    nbValidate.Visible = true;
                    nbValidate.NotificationBoxType = NotificationBoxType.Warning;
                    nbValidate.Text = "Enter a valid CIA password and save it again.";
                    return;
                }
            }

            var login = new Login
            {
                UserName = tbUserName.Text,
                Password = password
            };
            string error = "";
            nbValidate.Visible = true;
            if ( CIAResearch.CIAResearch.Validate( login, client, out error ) )
            {
                nbValidate.Title = "Success";
                nbValidate.Text = "Credentials Validated Properly";
                nbValidate.NotificationBoxType = NotificationBoxType.Success;
            }
            else
            {
                nbValidate.Title = "Validation Failed";
                nbValidate.Text = HttpUtility.HtmlEncode( error );
                nbValidate.NotificationBoxType = NotificationBoxType.Warning;
            }
        }

        protected void btnSaveNew_Click( object sender, EventArgs e )
        {
            if ( !CanManageSettings )
            {
                return;
            }

            if ( tbNewPassword.Text != tbNewPassword2.Text )
            {
                nbValidate.Visible = true;
                nbValidate.Text = "Passwords did not match.";
                return;
            }

            var accessRequest = new CIAAccessRequest
            {
                RequestType = ddlNewRequestType.SelectedValue,
                UserName = tbNewUserName.Text,
                Password = tbNewPassword.Text,
                FirstName = tbNewFirstName.Text,
                MiddleInitial = tbNewMiddleInitial.Text,
                LastName = tbNewLastName.Text,
                BranchName = tbNewBranchName.Text,
                ClientName = tbNewClientName.Text,
                ClientEmail = tbNewEmail.Text,
                ClientEmail2 = tbNewEmail2.Text,
                StreetAddress1 = aNewAddress.Street1,
                StreetAddress2 = aNewAddress.Street2,
                City = aNewAddress.City,
                State = aNewAddress.State,
                ZipCode = aNewAddress.PostalCode,
                PhoneNumber = pnNewPhoneNumber.Text
            };

            var data = CIAResearch.CIAResearch.SubmitAccountRequest( accessRequest );

            if ( data != null && string.IsNullOrWhiteSpace( data.Error ) )
            {
                if ( data.Status != "Rejected" )
                {
                    pnlEdit.Visible = true;
                    pnlNew.Visible = false;
                    btnShowNew.Visible = true;
                    btnShowEdit.Visible = false;
                    nbValidate.NotificationBoxType = NotificationBoxType.Info;
                }
                else
                {
                    nbValidate.NotificationBoxType = NotificationBoxType.Warning;
                }

                nbValidate.Visible = true;
                nbValidate.Title = HttpUtility.HtmlEncode( data.Status );
                nbValidate.Text = HttpUtility.HtmlEncode( data.Message );
            }
            else
            {
                nbValidate.Visible = true;
                nbValidate.Text = "There was an issue with your request. Please contact CIA for assistance.";
            }
        }

        protected void btnShowNew_Click( object sender, EventArgs e )
        {
            if ( !CanManageSettings )
            {
                return;
            }

            pnlEdit.Visible = false;
            pnlNew.Visible = true;
            btnShowNew.Visible = false;
            btnShowEdit.Visible = true;
        }

        protected void btnShowEdit_Click( object sender, EventArgs e )
        {
            if ( !CanManageSettings )
            {
                return;
            }

            pnlEdit.Visible = true;
            pnlNew.Visible = false;
            btnShowNew.Visible = true;
            btnShowEdit.Visible = false;
        }

        protected void lbRefresh_Click( object sender, EventArgs e )
        {
            if ( !CanManageSettings )
            {
                return;
            }

            RefreshPackages();
            ShowDetail();
        }


    }
}
