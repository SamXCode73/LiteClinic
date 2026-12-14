using LiteClinic.Models;
using LiteClinic.Models.Enums;
using LiteClinic.Repository;
using LiteClinic.ViewModels;
using Microsoft.VisualBasic;
using Syncfusion.UI.Xaml.Charts;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Net.Http;
using System.Net.Sockets;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Telegram.Bot;
using Telegram.Bot.Types;
using Windows.ApplicationModel;
using Windows.Media.AppBroadcasting;

namespace LiteClinic.Services
{
    public class DoctorNotificationService(DoctorsRepository doctorRepo, PatientsRepository patientsRepo, LoginPageViewModel loginPageViewModel)
    {
        
        private readonly LoginPageViewModel? _loginPageViewModel = loginPageViewModel;
        private readonly DoctorsRepository _doctorRepo = doctorRepo;

        private readonly PatientsRepository _patientsRepo = patientsRepo;
        private readonly AppState? _appState = App.GlobalState;

        private int repeateDoctorsTimer => _appState!.DoctorNotificationIntervalMinutes;

        private readonly CancellationTokenSource _cts = new();

        private bool NotifyDoctor { get; set; } // Notifay flag onlyn not setting

        private bool NotifyDoctorWithPatientsOnly { get; set; } // Notifay flag onlyn not setting
        private DateTime DueDate { get; set; }
        string DueDateString => DueDate.ToString("d", CultureInfo.CurrentCulture);

        
        private async Task<bool> CheckInternetAsync()
        {
            try
            {
                //using var client = new HttpClient();
                //var response = await client.GetAsync("https://api.telegram.org");

                int timeoutMs = 3000; // 3 seconds timeout  

                using var client = new TcpClient();
                var connectTask = client.ConnectAsync("1.1.1.1", 53); // Cloudflare DNS over TCP
                var timeoutTask = Task.Delay(timeoutMs);

                var completedTask = await Task.WhenAny(connectTask, timeoutTask);

                if (completedTask == connectTask && client.Connected)
                {
                    Logger.LogInfo($"{this.GetType().Name} - Internet connectivity check successful in Patients Notification. TCP connection established to 1.1.1.1:53");
                    return true;
                }
                else
                {
                    Logger.LogInfo($"{this.GetType().Name} - Internet connectivity check failed in Patients Notification. TCP connection timed out or failed.");
                    NotificationHelper.ShowNotification("Connectivity Error", "Internet connectivity check failed. \"TCP connection timed out or failed.\"");
                    return false;
                }

            }
            catch (Exception ex)
            {                
                Logger.LogError(ex, $"Internet connectivity check failed in Doctor Notification. {this.GetType().Name}");
                return false;
            }
        }

        public async Task RunNotifications()
        {
            try
            {
                // Check first check boxes 
                if (!App.GlobalState.NotifyDoctor && !App.GlobalState.NotifyDoctorWithPatientsOnly)
                {
                    NotificationHelper.ShowNotification(
                        "Doctors Notifications Stopped",
                        "Doctors notifications have been stopped. You can restart them anytime from the Settings page."
                    );
                    Logger.LogInfo($"{this.GetType().Name} - Doctor notifications are disabled in settings. Service will not run.");
                    return;
                }

                int counter = 0;
                DateTime lastRestDate = DateTime.Now;

                while (true)
                {
                    // Reset flags at midnight
                    var now = DateTime.Now;
                    if (now.Date > lastRestDate)
                    {
                        NotifyDoctor = false;
                        NotifyDoctorWithPatientsOnly = false;
                        lastRestDate = now.Date;
                        Logger.LogInfo($"{this.GetType().Name} cycle counter reset, midnight reached.");
                    }

                    counter++;
                    NotificationHelper.ShowNotification("Doctor Notification Service", $"Doctor notification service is running.");

                    bool online = await CheckInternetAsync();

                    var targetDate = now.AddDays(1); // notify for tomorrow
                    if (online)
                    {
                        var schedules = await _doctorRepo.GetSchedulesWithServices();

                        // Group schedules by Doctor + DayOfWeek + WeekNumbers
                        var groupedSchedules = schedules
                            .GroupBy(s => new { s.DoctorId, s.DayOfWeek, s.WeekNumbers });

                        foreach (var group in groupedSchedules)
                        {
                            // Combine all intervals for this doctor/day/week
                            string allIntervals = string.Join(
                                Environment.NewLine,
                                group.Select(g =>
                                {
                                    var parts = (g.TimeFromTo ?? string.Empty).Split('-');

                                    if (parts.Length >= 2)
                                    {
                                        if (g.NotifyAr)
                                        {
                                            return $"من {parts[0].Trim()} إلى {parts[1].Trim()}";
                                        }

                                        else if (g.NotifyFr)
                                        {
                                            return $"De {parts[0].Trim()} À {parts[1].Trim()}";
                                        }
                                        else
                                        {
                                            return $"From {parts[0].Trim()} To {parts[1].Trim()}";
                                        }
                                    }

                                    return g.TimeFromTo;
                                })
                                .Where(t => !string.IsNullOrWhiteSpace(t)));

                            // Use one schedule as representative, overwrite TimeFromTo with combined string
                            var representative = group.First();
                            representative.TimeFromTo = allIntervals;
                        

                            if (IsNotificationDue(representative))
                            {
                                try
                                {
                                    bool sendAttendanceReminder = App.GlobalState.NotifyDoctor;

                                    bool sendAppointmentReminder = App.GlobalState.NotifyDoctorWithPatientsOnly;

                                    // 1. Send Notification bothe for attended day of week with time
                                    if (sendAttendanceReminder)
                                    {
                                        if (!NotifyDoctor)
                                        await SendNotificationAsync(representative);
                                        //await Task.Delay(800);
                                    }

                                    // 2. Send only patient appointment list to this doctor

                                    if (sendAppointmentReminder)
                                    {
                                        if (!NotifyDoctorWithPatientsOnly)
                                            await SendDoctorAppointmentNotificationAsync(representative);
                                        //await Task.Delay(800);
                                    }

                                    // Apply the log Notification.
                                    // after applying it will jsut run but it will not send anymore notifcation
                                    // for this doctor for this day of week and week number
                                    await ApplyNotificationLog(representative);


                                }
                                catch (Exception ex)
                                {
                                    Logger.LogError(ex, $"Failed to send notification for Dr. {representative.DoctorFullName} | {this.GetType().Name}");
                                }
                                finally
                                {
                                    NotifyDoctor = false;
                                    NotifyDoctorWithPatientsOnly = false;
                                    //Slightly Delay to avoid overwhelming the system if multiple notifications are sent in quick succession
                                    await Task.Delay(800);
                                }
                            }
                        }
                    }
                    else
                    {
                        Logger.LogInfo($"{this.GetType().Name} - Internet offline, skipping notification cycle. {counter}");
                    }

                    Logger.LogInfo($"{this.GetType().Name} cycle {counter} complete. Sleeping for 15 minutes (Doctors).");
                    await Task.Delay(TimeSpan.FromMinutes(repeateDoctorsTimer), _cts.Token);
                }
            }
            catch (TaskCanceledException)
            {
                Logger.LogInfo($"{this.GetType().Name} - Doctor notification service task canceled.");
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, $"Unexpected error in DoctorNotificationService.RunNotifications. {this.GetType().Name}");
            }
        }

        private bool IsNotificationDue(NotificationDataDoctor schedule)
        {
            var now = DateTime.Now;
            var targetDate = now.Date.AddDays(1); // notify for tomorrow
            DueDate = targetDate;
            string sentAt = string.Empty;
            int doctorId = 0;
            int notifyDoctor = 0;

            bool alreadyNotifiedToday = false;

            // Check if we already sent a "tomorrow" reminder today
            try
            {

                using var conn = DatabaseHelper.GetConnection();
                conn.Open();
                using var cmd = conn.CreateCommand();
                cmd.CommandText = @"
SELECT NotifyDoctor, DoctorId, strftime('%Y-%m-%d', SentAt), targetDate
FROM DoctorNotificationHistory
WHERE ScheduleId = @ScheduleId 
AND NotifyFlag = 2
AND targetDate = @targetDate;";

                cmd.Parameters.AddWithValue("@ScheduleId", schedule.ScheduleAutoId);
                cmd.Parameters.AddWithValue("@targetDate", targetDate.ToString("yyyy-MM-dd"));

                using var reader = cmd.ExecuteReader();
                if (reader.Read())
                {
                    notifyDoctor = reader.GetInt32(0);
                    doctorId = reader.GetInt32(1);
                    sentAt = reader.GetString(2);

                    alreadyNotifiedToday = notifyDoctor == 1;

                    var thisTRGETDate = reader.GetString(3);

                }
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, $"Error in IsNotificationDue DB check (tomorrow reminder). {this.GetType().Name}");
            }

            if (alreadyNotifiedToday)
            {
                Logger.LogInfo($"Tomorrow reminder already sent today Skipping further notification. {this.GetType().Name}");
                return false;
            }

            // Time window (today, e.g., 8 AM – 11 AM) to send reminder for tomorrow's schedule
            // change time to test at any time if you want
            var startWindow = new TimeSpan(8, 0, 0);
            var endWindow = new TimeSpan(23, 0, 0);
            bool inWindow = now.TimeOfDay >= startWindow && now.TimeOfDay <= endWindow;

            // Respect doctor toggle
            bool notifyToggle = (_appState!.NotifyDoctor || _appState.NotifyDoctorWithPatientsOnly) && inWindow;

            // Day-of-week match (for tomorrow)
            bool matchesDay = string.Equals(schedule.DayOfWeek, targetDate.DayOfWeek.ToString(), StringComparison.OrdinalIgnoreCase);

            // Working day validation from settings ---
            bool isWorkingDay = false;
            switch (targetDate.DayOfWeek)
            {
                case DayOfWeek.Monday:
                    isWorkingDay = _appState?.NotifyOnMonday ?? false;
                    break;
                case DayOfWeek.Tuesday:
                    isWorkingDay = _appState?.NotifyOnTuesday ?? false;
                    break;
                case DayOfWeek.Wednesday:
                    isWorkingDay = _appState?.NotifyOnWednesday ?? false;
                    break;
                case DayOfWeek.Thursday:
                    isWorkingDay = _appState?.NotifyOnThursday ?? false;
                    break;
                case DayOfWeek.Friday:
                    isWorkingDay = _appState?.NotifyOnFriday ?? false;
                    break;
                case DayOfWeek.Saturday:
                    isWorkingDay = _appState?.NotifyOnSaturday ?? false;
                    break;
                case DayOfWeek.Sunday:
                    isWorkingDay = _appState?.NotifyOnSunday ?? false;
                    break;
            }

            // Week-of-month match (supports Week 1–5 and sometimes Week 6)
            bool matchesWeek = false;
            try
            {
                // Check if the schedule has week numbers defined (e.g., "1,3,5")
                if (!string.IsNullOrEmpty(schedule.WeekNumbers))
                {
                    // Split the string by commas and convert each part into an integer list
                    var weeks = schedule.WeekNumbers.Split(',')
                                                    .Select(w => int.Parse(w.Trim()));

                    // Get the first day of the current month (used for context, though not needed in this simplified formula)
                    var firstDayOfMonth = new DateTime(targetDate.Year, targetDate.Month, 1);

                    // Calculate which week of the month the target date falls into
                    // Example: Day 1–7 → Week 1, Day 8–14 → Week 2, etc.
                    // This can produce Week 6 if the month spills over
                    int weekOfMonth = ((targetDate.Day - 1) / 7) + 1;

                    // Check if the calculated week number is in the doctor’s allowed weeks
                    matchesWeek = weeks.Contains(weekOfMonth);
                }
                else
                {
                    // If no week restriction is set, always match
                    matchesWeek = true;
                }
            }

            catch (Exception ex)
            {
                Logger.LogError(ex, "Error parsing WeekNumbers in IsNotificationDue (tomorrow).");
            }

            // Final decision
            if (notifyToggle && matchesDay && matchesWeek && isWorkingDay)
            {

                return true;
            }            
            
            // In Case NotifyDoctor is false
            //if (!notifyToggle && matchesDay && matchesWeek && isWorkingDay)
            //{
            //    NotifyDoctorWithPatientsOnly = true;
            //    return true;
            //}

            //NotifyDoctor = false;
            //NotifyDoctorWithPatientsOnly = false;
            return false;
        }

        private async Task SendNotificationAsync(NotificationDataDoctor schedule)
        {
            try
            {
                var v = Package.Current.Id.Version;
                string fullVersion = $"{v.Major}.{v.Minor}.{v.Build}.{v.Revision}";
                var vm = new MessagingIntegrationPageViewModel();

                // Step 1: Decrypt token from DB
                var result = vm.DecryptFromBase64(ProviderType.Telegram);
                string token = result.Token;
                string chatId = schedule.ServiceId!; // doctor’s chatId from DoctorServiceIds

                if (string.IsNullOrEmpty(token) || string.IsNullOrEmpty(chatId))
                {
                    Logger.LogInfo("Token or ChatId missing, cannot send doctor notification.");
                    return;
                }

                    // Step 3: Build reminder texts based on NotifyEn flag / NotifyAr flags / NotifyFr flags
                    var messages = new List<string>();

                // English Notifiction
                if (schedule.NotifyEn)
                {
                    string reminderEn = @$"{_appState?.ClinicName} - Doctor Reminder
Hello Dr. {schedule.DoctorFullName},
You have a scheduled appointment:
• Day: {schedule.DayOfWeek}
• Date: {DueDateString}
Clinic hours for you tomorrow:
{schedule.TimeFromTo}

LiteClinic V{fullVersion}
---
LiteClinic is free — download it today from the Microsoft Store!";
                    messages.Add(reminderEn);
                }

                //Arabic Notification
                if (schedule.NotifyAr)
                {
                    string reminderAr = @$"{_appState?.ClinicName} - تذكير الطبيب
مرحباً د. {schedule.DoctorFullName},
لديك موعد مجدول:
• اليوم: {schedule.DayOfWeek}
• التاريخ: {DueDateString}
ساعات دوامك غداً:
{schedule.TimeFromTo}

لايت كلينك نسخة رقم {fullVersion}
---
لايت كلينك نسخة مجانية — حمّلها الآن من متجر Microsoft!";
                    messages.Add(reminderAr);
                }

                // French Notifcation
                if (schedule.NotifyFr)
                {
                    string reminderFr = @$"{_appState?.ClinicName} - Rappel du médecin
Bonjour Dr. {schedule.DoctorFullName},
Vous avez un rendez-vous prévu :
• Jour : {schedule.DayOfWeek}
• Date : {DueDateString}
Vos horaires de présence demain :
{schedule.TimeFromTo}

LiteClinic V{fullVersion}
---
LiteClinic est une version gratuite — téléchargez-la dès aujourd'hui depuis le Microsoft Store!";
                    messages.Add(reminderFr);
                }

                if (messages.Count == 0)
                {
                    // You can dedbug here to see if this is expected or if there's a configuration issue
                    // For Example:"[SendNotificationAsync] No messages prepared (NotifyEn/NotifyAr both false). Skipping send.")
                    return;
                }

                // Step 4: Send one or both messages
                foreach (var msg in messages)
                {
                    try
                    {
                        // You add Logger infor if you need
                        // Logger.LogInfo($"Sending Telegram message to Dr. {schedule.DoctorFullName} (ChatId: {chatId})", $"Message: {msg}");
                        if (_loginPageViewModel!.BotClient != null)
                            await _loginPageViewModel.BotClient.SendMessage(
                            chatId: chatId,
                            text: msg
                        );
                        // You can add LoggerInfor here to check if message sent successfully                        
                        Logger.LogInfo($"Telegram message sent to Dr. {schedule.DoctorFullName} (ChatId: {chatId}).");
                    }
                    catch (Exception exInner)
                    {
                        string key = "TELEGRAM_ERROR_EX";
                        Logger.LogError(exInner, $"{key}: Error sending Telegram message to Dr. {schedule.DoctorFullName}");
                    }
                }

                Logger.LogInfo($"Telegram notification(s) sent to Doctor {schedule.DoctorFullName} for {schedule.DayOfWeek}, weeks {schedule.WeekNumbers}");
            }
            catch (Exception ex)
            {
                string key = "TELEGRAM_ERROR_EX";
                Logger.LogError(ex, $"{key}: Error sending Telegram notification to Doctor {schedule.DoctorFullName}.");
                // Optional: fallback to SMS/email here
            }
        }

        private async Task SendDoctorAppointmentNotificationAsync(
            NotificationDataDoctor schedule)
        {
            try
            {
                var targetDate = DateTime.Now.Date.AddDays(1);                

                var v = Package.Current.Id.Version;
                string fullVersion = $"{v.Major}.{v.Minor}.{v.Build}.{v.Revision}";

                // Get tomorrow appointments for this doctor only
                var doctorAppointments = (await _patientsRepo.GetAppointmentsWithServices())
                    .Where(a =>
                        a.DoctorId == schedule.DoctorId &&
                        a.AppointmentDate.Date == targetDate.Date)
                    .OrderBy(a => a.AppointmentTime)
                    .ToList();

                //Debug.WriteLine($"Target Date: {targetDate}");

                //foreach (var a in doctorAppointments)
                //{
                //    Debug.WriteLine($"{a.AppointmentDate:yyyy-MM-dd} | {a.AppointmentTime} |{a.PatientFullName}");
                //}

                // No appointments tomorrow
                if (doctorAppointments.Count == 0)
                    return;                

                // Telegram token
                var vm = new MessagingIntegrationPageViewModel();
                var result = vm.DecryptFromBase64(ProviderType.Telegram);
                string token = result.Token;

                // Doctor chat id already comes from the schedule
                string chatId = schedule.ServiceId ?? string.Empty;

                if (string.IsNullOrWhiteSpace(token) ||
                    string.IsNullOrWhiteSpace(chatId))
                {
                    return;
                }

                // Build reminder texts based on NotifyEn flag / NotifyAr flags / NotifyFr flags

                var messages = new List<string>();

                // English Notifiction
                if (schedule.NotifyEn)
                {
                    string appointmentLines = string.Join(
                        Environment.NewLine,
                        doctorAppointments.Select(a =>
                            $"{a.AppointmentTime:hh\\:mm} - {a.FirstName} {a.LastName}")
                    );
                    string reminderEn =
@$"{_appState?.ClinicName} - Doctor Reminder
Hello Dr. {schedule.DoctorFullName},

You have scheduled patient appointments tomorrow.
• Day: {schedule.DayOfWeek}
• Date: {DueDateString}

Appointments:
{appointmentLines}
----------------------------------

LiteClinic V{fullVersion}
---
LiteClinic is free — download it today from the Microsoft Store!";

                    messages.Add(reminderEn);
                }

                // Arabic Notification
                if (schedule.NotifyAr)
                {
                    string appointmentLines = string.Join(
                        Environment.NewLine,
                        doctorAppointments.Select(a =>
                            $"{a.AppointmentTime:hh\\:mm} - {a.FirstName} {a.LastName}")
                    );

                    string reminderAr = @$"
{_appState?.ClinicName} - تذكير الطبيب

مرحباً د. {schedule.DoctorFullName}،

لديك مواعيد مرضى مجدولة ليوم غد.
• اليوم: {schedule.DayOfWeek}
• التاريخ: {DueDateString}

المواعيد:
{appointmentLines}
----------------------------------

LiteClinic V{fullVersion}
---
لايت كلينك مجاني — قم بتنزيله اليوم من متجر Microsoft Store!";

                    messages.Add(reminderAr);
                }

                // French Notification
                if (schedule.NotifyFr)
                {
                    string appointmentLines = string.Join(
                        Environment.NewLine,
                        doctorAppointments.Select(a =>
                            $"{a.AppointmentTime:hh\\:mm} - {a.FirstName} {a.LastName}")
                    );

                    string reminderFr = @$"
{_appState?.ClinicName} - Rappel du médecin

Bonjour Dr. {schedule.DoctorFullName},

Vous avez des rendez-vous de patients programmés pour demain.
• Jour : {schedule.DayOfWeek}
• Date : {DueDateString}

Rendez-vous :
{appointmentLines}
----------------------------------

LiteClinic V{fullVersion}
---
LiteClinic est gratuit — téléchargez-le dès aujourd'hui depuis le Microsoft Store !";

                    messages.Add(reminderFr);
                }
            
                if (messages.Count == 0)
                    {
                        // You can dedbug here to see if this is expected or if there's a configuration issue
                        // For Example:"[SendNotificationAsync] No messages prepared (NotifyEn/NotifyAr both false). Skipping send.")
                        return;
                    }

            // Step 4: Send one or both messages
                foreach (var msg in messages)
                {
                    try
                    {
                        // You add Logger infor if you need
                        // Logger.LogInfo($"Sending Telegram message to Dr. {schedule.DoctorFullName} (ChatId: {chatId})", $"Message: {msg}");
                        if (_loginPageViewModel!.BotClient != null)
                            await _loginPageViewModel.BotClient.SendMessage(
                            chatId: chatId,
                            text: msg
                        );
                        // You can add LoggerInfor here to check if message sent successfully                        
                        Logger.LogInfo($"Telegram message sent to Dr. {schedule.DoctorFullName} (ChatId: {chatId}), with patients details.");
                    }
                    catch (Exception exInner)
                    {
                        string key = "TELEGRAM_ERROR_EX";
                        Logger.LogError(exInner, $"{key}: Error sending Telegram message to Dr. {schedule.DoctorFullName}");
                    }
                }           
            }
            catch (Exception ex)
            {
                string key = "TELEGRAM_ERROR_EX";
                Logger.LogError(ex, $"{key}: Error sending Telegram notification to Doctor {schedule.DoctorFullName}.");
                // Optional: fallback to SMS/email here
            }

        }

        private async Task ApplyNotificationLog(NotificationDataDoctor schedule)
        {

            // Apply log file will check if the log is exsist first adn update the flag (NotifyFlag) to 2
            // (SentForDoctor) and update the SentAt date and time.
            // If no it will insert new recordd

            var targetDate = DateTime.Now.Date.AddDays(1);
            var loggedUser = 
                $"Logged Username: {_appState?.LoggedUserName ?? "Unknown"} - Window Username: {Environment.UserName}";
            // 3. Open database connection to log history
            using var conn = DatabaseHelper.GetConnection();
            await conn.OpenAsync();

            // Step 1: Check if record already exists for today
            using var checkCmd = conn.CreateCommand();
            checkCmd.CommandText = @"
                            SELECT COUNT(*) 
                            FROM DoctorNotificationHistory
                            WHERE ScheduleId = @ScheduleId 
                              AND DoctorId = @DoctorId
                              AND targetDate = @targetDate
                              AND NotifyFlag = @NotifyFlag;";

            checkCmd.Parameters.AddWithValue("@ScheduleId", schedule.ScheduleAutoId);
            checkCmd.Parameters.AddWithValue("@DoctorId", schedule.DoctorId);
            checkCmd.Parameters.AddWithValue("@targetDate", targetDate);
            checkCmd.Parameters.AddWithValue("@NotifyFlag", 2);


            var scalarResult = checkCmd.ExecuteScalar();
            long existsCount = (scalarResult == null || scalarResult == DBNull.Value) ? 0 : Convert.ToInt64(scalarResult);
            bool exists = existsCount > 0;

            if (exists)
            {
                try
                {
                    // Step 2: Update existing record in case something went wrong and record was not updated properly
                    // example power outage or something else, we will update the record for today  
                    using var updateCmd = conn.CreateCommand();
                    updateCmd.CommandText = @"
                                    UPDATE DoctorNotificationHistory
                                    SET ProviderType = @ProviderType,
                                        NotifyFlag = @NotifyFlag,
                                        NotifyDoctor = @NotifyDoctor,
                                        SentAt = @SentAt,
                                        LoggedInUser = @LoggedInUser,
                                        targetDate = @targetDate
                                    WHERE ScheduleId = @ScheduleId
                                      AND DoctorId = @DoctorId
                                      AND strftime('%Y-%m-%d', LogDate) = strftime('%Y-%m-%d','now');";

                    updateCmd.Parameters.AddWithValue("@ScheduleId", schedule.ScheduleAutoId);
                    updateCmd.Parameters.AddWithValue("@DoctorId", schedule.DoctorId);
                    updateCmd.Parameters.AddWithValue("@ProviderType", ProviderType.Telegram.ToString());
                    updateCmd.Parameters.AddWithValue("@NotifyFlag", (int)NotifyFlag.SentForDoctor);
                    updateCmd.Parameters.AddWithValue("@NotifyDoctor", 1);
                    updateCmd.Parameters.AddWithValue("@SentAt", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
                    updateCmd.Parameters.AddWithValue("@LoggedInUser", loggedUser);
                    updateCmd.Parameters.AddWithValue("@targetDate", targetDate.ToString("yyyy-MM-dd"));

                    await updateCmd.ExecuteNonQueryAsync();
                }
                catch (Exception ex)
                {
                    string key = "FAILED_TO_UPDATE_DOCTOR_NOTIFICATION_SETTING_TABLE";
                    Logger.LogError(ex, $" {key} | Failed to update logging for Dr. {schedule.DoctorFullName} | {this.GetType().Name}");
                }
            }
            else
            {
                try
                {
                    // Step 3: Insert new record
                    using var insertCmd = conn.CreateCommand();
                    insertCmd.CommandText = @"
                                    INSERT INTO DoctorNotificationHistory
                                        (ScheduleId, DoctorId, ProviderType, NotifyFlag, NotifyDoctor, SentAt, LogDate, LoggedInUser, targetDate)
                                    VALUES
                                        (@ScheduleId, @DoctorId, @ProviderType, @NotifyFlag, @NotifyDoctor, @SentAt, @LogDate, @LoggedInUser, @targetDate);";

                    insertCmd.Parameters.AddWithValue("@ScheduleId", schedule.ScheduleAutoId);
                    insertCmd.Parameters.AddWithValue("@DoctorId", schedule.DoctorId);
                    insertCmd.Parameters.AddWithValue("@ProviderType", ProviderType.Telegram.ToString());
                    insertCmd.Parameters.AddWithValue("@NotifyFlag", (int)NotifyFlag.SentForDoctor);
                    insertCmd.Parameters.AddWithValue("@NotifyDoctor", 1);
                    insertCmd.Parameters.AddWithValue("@SentAt", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
                    insertCmd.Parameters.AddWithValue("@LogDate", DateTime.Now.ToString("yyyy-MM-dd"));
                    insertCmd.Parameters.AddWithValue("@LoggedInUser", loggedUser);
                    insertCmd.Parameters.AddWithValue("@targetDate", targetDate.ToString("yyyy-MM-dd"));
                    
                    await insertCmd.ExecuteNonQueryAsync();
                }
                catch (Exception ex)
                {
                    string key = "FAILED_TO_INSERT_DOCTOR_NOTIFICATION_SETTING_TABLE";
                    Logger.LogError(ex, $" {key} | Failed to insert logging for Dr. {schedule.DoctorFullName} | {this.GetType().Name}");
                }
            }
        }
    }
}