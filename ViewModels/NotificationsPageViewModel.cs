using CommunityToolkit.Mvvm.Input;
using LiteClinic.Repository;
using LiteClinic.Services;
using LiteClinic.Views;
using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;
using Microsoft.Windows.ApplicationModel.Resources;
using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Input;
using Windows.Storage;


namespace LiteClinic.ViewModels
{
    public partial class NotificationsPageViewModel : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler? PropertyChanged;

        protected void OnPropertyChanged(string propertyName) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));

        private CancellationTokenSource _cts = new();
        private readonly ResourceLoader _loader = new();

        public ICommand NavigateToConfigPageCommand { get; }
        public IAsyncRelayCommand? ApplyNotificationsCommand { get; }
        public IAsyncRelayCommand? ApplyTimerNotificationsCommand { get; }
        public IAsyncRelayCommand? ApplyTimerDefaultNotificationsCommand { get; }

        public NotificationsPageViewModel() 
        {
            App.GlobalState.PropertyChanged += (s, e) =>
            {

                //Status messge and Status color
                if (e.PropertyName == nameof(AppState.StatusMessage))
                    StatusMessage = App.GlobalState.StatusMessage;

                if (e.PropertyName == nameof(AppState.StatusColor))
                    StatusColor = App.GlobalState.StatusColor;

                if (e.PropertyName == nameof(AppState.NotifyPatient24h))
                    OnPropertyChanged(nameof(NotifyPatient24h));
                if (e.PropertyName == nameof(AppState.NotifyPatient2h))
                    OnPropertyChanged(nameof(NotifyPatient2h));
                if (e.PropertyName == nameof(AppState.NotifyDoctor))
                    OnPropertyChanged(nameof(NotifyDoctor));
                if(e.PropertyName == nameof(AppState.NotifyDoctorWithPatientsOnly))
                    OnPropertyChanged(nameof(NotifyDoctorWithPatientsOnly));
                if (e.PropertyName == nameof(AppState.SendViaTelegram))
                    OnPropertyChanged(nameof(SendViaTelegram));



                //Wire all properties used in SettingsPage
                if (e.PropertyName == nameof(AppState.CanManageSettingsMenu))
                    OnPropertyChanged(nameof(CanManageSettingsMenu));
                if (e.PropertyName == nameof(AppState.CanViewSettingsMenu))
                    OnPropertyChanged(nameof(CanViewSettingsMenu));

                // Timer interval

                if (e.PropertyName == nameof(AppState.PatientNotificationStartDelayMinutes))
                    OnPropertyChanged(nameof(PatientNotificationStartDelayMinutes));
                if (e.PropertyName == nameof(AppState.PatientNotificationIntervalMinutes))
                    OnPropertyChanged(nameof(PatientNotificationIntervalMinutes));
                if (e.PropertyName == nameof(AppState.DoctorNotificationStartDelayMinutes))
                    OnPropertyChanged(nameof(DoctorNotificationStartDelayMinutes));
                if (e.PropertyName == nameof(AppState.DoctorNotificationIntervalMinutes))
                    OnPropertyChanged(nameof(DoctorNotificationIntervalMinutes));

            };

            NavigateToConfigPageCommand = new RelayCommand(NavigateToConfigPage);
            ApplyNotificationsCommand = new AsyncRelayCommand(UpdateNotificationSettingsAsync);
            ApplyTimerNotificationsCommand = new AsyncRelayCommand(UpdateTimerNotificationSettingsAsync);
            ApplyTimerDefaultNotificationsCommand = new AsyncRelayCommand(UpdateDefaultTimerNotificationSettingsAsync);

        }

        public bool CanManageSettingsMenu => App.GlobalState.CanManageSettingsMenu;
        public bool CanViewSettingsMenu => App.GlobalState.CanViewSettingsMenu;

        private string? _statusMessage;
        public string? StatusMessage
        {
            get => _statusMessage;
            set
            {
                _statusMessage = value;
                OnPropertyChanged(nameof(StatusMessage));
            }
        }

        private SolidColorBrush _statusColor = new SolidColorBrush(Colors.Black);
        public SolidColorBrush StatusColor
        {
            get => _statusColor;
            set
            {
                _statusColor = value;
                OnPropertyChanged(nameof(StatusColor));
            }
        }

        // Patient / Doctor / Telegram notifications
        private bool _notifyPatient24h = App.GlobalState.NotifyPatient24h;
        public bool NotifyPatient24h
        {
            get => _notifyPatient24h;
            set
            {
                if (_notifyPatient24h != value)
                {
                    // Only allow changes if parent is enabled
                    if (SendViaTelegram)
                    {
                        _notifyPatient24h = value;
                        App.GlobalState.NotifyPatient24h = value;
                        //_ = UpdateNotificationSettingsAsync();
                        if (ApplicationData.Current != null && ApplicationData.Current.LocalSettings != null && ApplicationData.Current.LocalSettings.Values != null)
                        {
                            ApplicationData.Current.LocalSettings.Values["NotifyPatient24h"] = value;
                        }
                        OnPropertyChanged(nameof(NotifyPatient24h));
                    }
                    else
                    {
                        // If parent is off, force false
                        _notifyPatient24h = false;
                        App.GlobalState.NotifyPatient24h = false;
                        OnPropertyChanged(nameof(NotifyPatient24h));
                    }
                }
            }
        }

        private bool _notifyPatient2h = App.GlobalState.NotifyPatient2h;
        public bool NotifyPatient2h
        {
            get => _notifyPatient2h;
            set
            {
                if (_notifyPatient2h != value)
                {
                    // Only allow changes if parent is enabled
                    if (SendViaTelegram)
                    {
                        _notifyPatient2h = value;
                        App.GlobalState.NotifyPatient2h = value;
                        //_ = UpdateNotificationSettingsAsync();
                        if (ApplicationData.Current != null && ApplicationData.Current.LocalSettings != null && ApplicationData.Current.LocalSettings.Values != null)
                        {
                            ApplicationData.Current.LocalSettings.Values["NotifyPatient2h"] = value;
                        }
                        OnPropertyChanged(nameof(NotifyPatient2h));
                    }
                    else
                    {
                        // If parent is off, force false
                        _notifyPatient2h = false;
                        App.GlobalState.NotifyPatient2h = false;
                        OnPropertyChanged(nameof(NotifyPatient2h));
                    }
                }
            }
        }

        private bool _notifyDoctor = App.GlobalState.NotifyDoctor;
        public bool NotifyDoctor
        {
            get => _notifyDoctor;
            set
            {
                if (_notifyDoctor != value)
                {
                    // Only allow changes if parent is enabled
                    if (SendViaTelegram)
                    {
                        _notifyDoctor = value;
                        App.GlobalState.NotifyDoctor = value;
                        //_ = UpdateNotificationSettingsAsync();
                        if (ApplicationData.Current != null && ApplicationData.Current.LocalSettings != null && ApplicationData.Current.LocalSettings.Values != null)
                        {
                            ApplicationData.Current.LocalSettings.Values["NotifyDoctor"] = value;
                        }
                        OnPropertyChanged(nameof(NotifyDoctor));
                    }
                    else
                    {
                        // If parent is off, force false
                        _notifyDoctor = false;
                        App.GlobalState.NotifyDoctor = false;
                        OnPropertyChanged(nameof(NotifyDoctor));
                    }
                }
            }
        }

        private bool _sendViaTelegram = App.GlobalState.SendViaTelegram;
        public bool SendViaTelegram
        {
            get => _sendViaTelegram;
            set
            {
                if (_sendViaTelegram != value)
                {
                    _sendViaTelegram = value;
                    App.GlobalState.SendViaTelegram = value;
                    //_ = UpdateNotificationSettingsAsync();
                    if (ApplicationData.Current != null && ApplicationData.Current.LocalSettings != null && ApplicationData.Current.LocalSettings.Values != null)
                    {
                        ApplicationData.Current.LocalSettings.Values["SendViaTelegram"] = value;
                    }
                    OnPropertyChanged(nameof(SendViaTelegram));

                    // Notify UI that children enabled state may change
                    OnPropertyChanged(nameof(AreNotificationsEnabled));

                    // If unchecked, reset children
                    if (!_sendViaTelegram)
                    {
                        NotifyPatient24h = false;
                        NotifyPatient2h = false;
                        NotifyDoctor = false;
                        NotifyDoctorWithPatientsOnly = false;

                        // Reset the local Setting too
                        if (ApplicationData.Current?.LocalSettings?.Values != null)
                        {
                            ApplicationData.Current.LocalSettings.Values["NotifyPatient24h"] = false;
                            ApplicationData.Current.LocalSettings.Values["NotifyPatient2h"] = false;
                            ApplicationData.Current.LocalSettings.Values["NotifyDoctor"] = false;
                            ApplicationData.Current.LocalSettings.Values["NotifyDoctorWithPatientsOnly"] = false;
                        }
                    }
                }
            }
        }

        private bool _notifyDoctorWithPatientsOnly = App.GlobalState.NotifyDoctorWithPatientsOnly;

        public bool NotifyDoctorWithPatientsOnly
        {
            get => _notifyDoctorWithPatientsOnly;
            set
            {
                if (_notifyDoctorWithPatientsOnly != value)
                {
                    _notifyDoctorWithPatientsOnly = value;
                    App.GlobalState.NotifyDoctorWithPatientsOnly = value;
                    //_ = UpdateNotificationSettingsAsync();
                    if (ApplicationData.Current != null && ApplicationData.Current.LocalSettings != null && ApplicationData.Current.LocalSettings.Values != null)
                    {
                        ApplicationData.Current.LocalSettings.Values["NotifyDoctorWithPatientsOnly"] = value;
                    }
                    OnPropertyChanged(nameof(NotifyDoctorWithPatientsOnly));
                }
            }
        }

        //---------------------------------------
        // Notification Timer Settings (Minutes)
        //---------------------------------------

        // Patient Notification Startup Delay
        private int _patientNotificationStartDelayMinutes =
            App.GlobalState.PatientNotificationStartDelayMinutes;

        public int PatientNotificationStartDelayMinutes
        {
            get => _patientNotificationStartDelayMinutes;
            set
            {
                if (_patientNotificationStartDelayMinutes != value)
                {
                    _patientNotificationStartDelayMinutes = value;

                    App.GlobalState.PatientNotificationStartDelayMinutes = value;

                    ApplicationData.Current.LocalSettings.Values[
                        "PatientNotificationStartDelayMinutes"] = value;

                    OnPropertyChanged(nameof(PatientNotificationStartDelayMinutes));
                }
            }
        }

        // Patient Notification Repeat Interval
        private int _patientNotificationIntervalMinutes =
            App.GlobalState.PatientNotificationIntervalMinutes;

        public int PatientNotificationIntervalMinutes
        {
            get => _patientNotificationIntervalMinutes;
            set
            {
                if (_patientNotificationIntervalMinutes != value)
                {
                    _patientNotificationIntervalMinutes = value;

                    App.GlobalState.PatientNotificationIntervalMinutes = value;

                    ApplicationData.Current.LocalSettings.Values[
                        "PatientNotificationIntervalMinutes"] = value;

                    OnPropertyChanged(nameof(PatientNotificationIntervalMinutes));
                }
            }
        }

        // Doctor Notification Startup Delay
        private int _doctorNotificationStartDelayMinutes =
            App.GlobalState.DoctorNotificationStartDelayMinutes;

        public int DoctorNotificationStartDelayMinutes
        {
            get => _doctorNotificationStartDelayMinutes;
            set
            {
                if (_doctorNotificationStartDelayMinutes != value)
                {
                    _doctorNotificationStartDelayMinutes = value;

                    App.GlobalState.DoctorNotificationStartDelayMinutes = value;

                    ApplicationData.Current.LocalSettings.Values[
                        "DoctorNotificationStartDelayMinutes"] = value;

                    OnPropertyChanged(nameof(DoctorNotificationStartDelayMinutes));
                }
            }
        }

        // Doctor Notification Repeat Interval
        private int _doctorNotificationIntervalMinutes =
            App.GlobalState.DoctorNotificationIntervalMinutes;

        public int DoctorNotificationIntervalMinutes
        {
            get => _doctorNotificationIntervalMinutes;
            set
            {
                if (_doctorNotificationIntervalMinutes != value)
                {
                    _doctorNotificationIntervalMinutes = value;

                    App.GlobalState.DoctorNotificationIntervalMinutes = value;

                    ApplicationData.Current.LocalSettings.Values[
                        "DoctorNotificationIntervalMinutes"] = value;

                    OnPropertyChanged(nameof(DoctorNotificationIntervalMinutes));
                }
            }
        }

        public bool AreNotificationsEnabled => SendViaTelegram;



        private async Task UpdateNotificationSettingsAsync()
        {
            try
            {
                // Show "please wait" status
                App.GlobalState.StatusColor = StatusColor = new SolidColorBrush(Colors.DarkOrange);
                App.GlobalState.StatusMessage = StatusMessage = _loader.GetString("Stp_StatusMessageApplyingChanges");

                await Task.Delay(1000); // slight delay to ensure AppState is updated and DB

                await SettingsRepository.UpdateNotificationSettingsAsync(
                    SendViaTelegram,
                    NotifyPatient24h,
                    NotifyPatient2h,
                    NotifyDoctor,
                    NotifyDoctorWithPatientsOnly,
                    Models.Enums.ProviderType.Telegram
                );

                // Sync global state
                App.GlobalState.NotifyDoctor = NotifyDoctor;
                App.GlobalState.NotifyPatient2h = NotifyPatient2h;
                App.GlobalState.NotifyPatient24h = NotifyPatient24h;
                App.GlobalState.SendViaTelegram = SendViaTelegram;

                // Success message
                App.GlobalState.StatusColor = StatusColor = new SolidColorBrush(Colors.Teal);
                App.GlobalState.StatusMessage = StatusMessage = _loader.GetString("Stp_StatusMessageChangesAppliedSuccessfully");

                // Reset back to neutral after delay
                await Task.Delay(2000, _cts.Token);
                App.GlobalState.StatusColor = StatusColor = new SolidColorBrush(Colors.Black);
                App.GlobalState.StatusMessage = StatusMessage = string.Empty;
            }
            catch (TaskCanceledException)
            {
                // Ignore cancellation
                return;
            }
            catch (Exception ex)
            {
                // Localized error message
                //StatusMessage = _loader.GetString("Stp_ErrorUpdatingNotificationSettings");
                //StatusColor = new SolidColorBrush(Colors.Red);

                const string errorTag = "[ERR_NOTIFICATION_UPDATE]";
                Logger.LogError(ex, $"{errorTag} Error updating notification settings. UserId={App.GlobalState.LoggedUserId}");

                App.GlobalState.StatusColor = StatusColor = new SolidColorBrush(Colors.Red);
                App.GlobalState.StatusMessage = StatusMessage = string.Format(
                    _loader.GetString("Stp_StatusMessageErrorLogCheck"),
                    errorTag
                );
            }
        }

        private async Task UpdateTimerNotificationSettingsAsync()
        {
            try
            {
                //Validate all timer with specifice minutes values are greater than 0  min andd les than 16 min
                if (PatientNotificationStartDelayMinutes < 1 || PatientNotificationStartDelayMinutes > 15 ||
                    PatientNotificationIntervalMinutes < 1 || PatientNotificationIntervalMinutes > 15 ||
                    DoctorNotificationStartDelayMinutes < 1 || DoctorNotificationStartDelayMinutes > 15 ||
                    DoctorNotificationIntervalMinutes < 1 || DoctorNotificationIntervalMinutes > 15)
                {

                    App.GlobalState.StatusColor = StatusColor = new SolidColorBrush(Colors.Red);
                    App.GlobalState.StatusMessage = StatusMessage = _loader.GetString("Stp_ErrorTimerSettingsOutOfRange");

                    PatientNotificationStartDelayMinutes = App.GlobalState.PatientNotificationStartDelayMinutes =3;
                    PatientNotificationIntervalMinutes = App.GlobalState.PatientNotificationIntervalMinutes = 9;
                    DoctorNotificationStartDelayMinutes = App.GlobalState.DoctorNotificationStartDelayMinutes = 5;
                    DoctorNotificationIntervalMinutes = App.GlobalState.DoctorNotificationIntervalMinutes = 9;

                    await Task.Delay(3000, _cts.Token);
                    App.GlobalState.StatusColor = StatusColor = new SolidColorBrush(Colors.Black);
                    App.GlobalState.StatusMessage = StatusMessage = string.Empty;

                    return;
                }

                // Validate Start time between Paytient nd Doctor will not be equal time
                if (PatientNotificationStartDelayMinutes == DoctorNotificationStartDelayMinutes)
                {
                    //StatusMessage = _loader.GetString("Stp_ErrorTimerStartTimesEqual");
                    //StatusColor = new SolidColorBrush(Colors.Red);

                    App.GlobalState.StatusColor = StatusColor = new SolidColorBrush(Colors.Red);
                    App.GlobalState.StatusMessage = StatusMessage = _loader.GetString("Stp_ErrorTimerStartTimesEqual");

                    // Restore Defautl values
                    PatientNotificationStartDelayMinutes = App.GlobalState.PatientNotificationStartDelayMinutes = 3;
                    PatientNotificationIntervalMinutes = App.GlobalState.PatientNotificationIntervalMinutes = 9;
                    DoctorNotificationStartDelayMinutes = App.GlobalState.DoctorNotificationStartDelayMinutes = 5;
                    DoctorNotificationIntervalMinutes = App.GlobalState.DoctorNotificationIntervalMinutes = 9;

                    await Task.Delay(3000, _cts.Token);
                    App.GlobalState.StatusColor = StatusColor = new SolidColorBrush(Colors.Black);
                    App.GlobalState.StatusMessage = StatusMessage = string.Empty;

                    return;
                }

                // Show "please wait" status
                App.GlobalState.StatusColor = StatusColor = new SolidColorBrush(Colors.DarkOrange);
                App.GlobalState.StatusMessage = StatusMessage = _loader.GetString("Stp_StatusMessageApplyingChanges");

                await Task.Delay(1000); // slight delay to ensure AppState is updated and DB

                await SettingsRepository.UpdateTimerNotificationSettingsAsync(
                    PatientNotificationStartDelayMinutes,
                    PatientNotificationIntervalMinutes,
                    DoctorNotificationStartDelayMinutes,
                    DoctorNotificationIntervalMinutes
                );

                // Sync global state
                PatientNotificationStartDelayMinutes = App.GlobalState.PatientNotificationStartDelayMinutes;
                PatientNotificationIntervalMinutes = App.GlobalState.PatientNotificationIntervalMinutes;
                DoctorNotificationStartDelayMinutes = App.GlobalState.DoctorNotificationStartDelayMinutes;
                DoctorNotificationIntervalMinutes = App.GlobalState.DoctorNotificationIntervalMinutes;

                // Success message
                App.GlobalState.StatusColor = StatusColor = new SolidColorBrush(Colors.Teal);
                App.GlobalState.StatusMessage = StatusMessage = _loader.GetString("Stp_StatusMessageTimerChangesAppliedSuccessfully");

                // Reset back to neutral after delay
                await Task.Delay(2000, _cts.Token);
                App.GlobalState.StatusColor = StatusColor = new SolidColorBrush(Colors.Black);
                App.GlobalState.StatusMessage = StatusMessage = string.Empty;
            }
            catch (TaskCanceledException)
            {
                // Ignore cancellation
                return;
            }
            catch (Exception ex)
            {

                const string errorTag = "[ERR_TIMER_NOTIFICATION_UPDATE]";
                Logger.LogError(ex, $"{errorTag} Error updating timer notification settings. UserId={App.GlobalState.LoggedUserId} - {GetType().Name}");

                App.GlobalState.StatusColor = StatusColor = new SolidColorBrush(Colors.Red);
                App.GlobalState.StatusMessage = StatusMessage = string.Format(
                    _loader.GetString("Stp_TimerStatusMessageErrorLogCheck"),
                    errorTag
                );
            }

        }


        private async Task UpdateDefaultTimerNotificationSettingsAsync()
        {
            try
            {
                // Show "please wait" status
                App.GlobalState.StatusColor = StatusColor = new SolidColorBrush(Colors.DarkOrange);
                App.GlobalState.StatusMessage = StatusMessage = _loader.GetString("Stp_StatusMessageApplyingChanges");

                await Task.Delay(1000); // slight delay to ensure AppState is updated and DB
                await SettingsRepository.UpdateDefaultTimerNotificationSettingsAsync();
                // Sync global state
                PatientNotificationStartDelayMinutes = App.GlobalState.PatientNotificationStartDelayMinutes = 3;
                PatientNotificationIntervalMinutes = App.GlobalState.PatientNotificationIntervalMinutes = 9;
                DoctorNotificationStartDelayMinutes = App.GlobalState.DoctorNotificationStartDelayMinutes = 5;
                DoctorNotificationIntervalMinutes = App.GlobalState.DoctorNotificationIntervalMinutes = 9;
                // Success message
                App.GlobalState.StatusColor = StatusColor = new SolidColorBrush(Colors.Teal);
                App.GlobalState.StatusMessage = StatusMessage = _loader.GetString("Stp_StatusMessageTimerChangesAppliedSuccessfully");
                // Reset back to neutral after delay
                await Task.Delay(2000, _cts.Token);
                App.GlobalState.StatusColor = StatusColor = new SolidColorBrush(Colors.Black);
                App.GlobalState.StatusMessage = StatusMessage = string.Empty;
            }
            catch (TaskCanceledException)
            {
                // Ignore cancellation
                return;
            }
            catch (Exception ex)
            {
                // Localized error message
                //StatusMessage = _loader.GetString("Stp_ErrorUpdatingTimerNotificationSettings");
                //StatusColor = new SolidColorBrush(Colors.Red);

                const string errorTag = "[ERR_TIMER_NOTIFICATION_UPDATE]";
                Logger.LogError(ex, $"{errorTag} Error updating timer notification settings. UserId={App.GlobalState.LoggedUserId} - {GetType().Name}");
                App.GlobalState.StatusColor = StatusColor = new SolidColorBrush(Colors.Red);
                App.GlobalState.StatusMessage = StatusMessage = string.Format(
                    _loader.GetString("Stp_TimerStatusMessageErrorLogCheck"),
                    errorTag
                );
            }
        }

        private void NavigateToConfigPage()
        {
            // TODO: Navigation logic to helper/config page
            MainPage.GetContentFrame()?.Navigate(typeof(MessagingIntegrationPage));
        }

        public void ClearSettingsMemory()
        {
            // Reset transient UI state
            App.GlobalState.StatusMessage = StatusMessage = string.Empty;
            App.GlobalState.StatusColor = StatusColor = new SolidColorBrush(Colors.Black);


            // Cancel CTS
            _cts.Cancel();
        }
    }
}
