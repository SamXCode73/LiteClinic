using LiteClinic.Models;
using LiteClinic.Models.Enums;
using LiteClinic.Services;
using LiteClinic.ViewModels;
using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;
using Microsoft.UI.Xaml.Navigation;
using Microsoft.UI.Xaml.Shapes;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Runtime.InteropServices.WindowsRuntime;
using System.Threading;
using System.Threading.Tasks;
using Windows.Foundation;
using Windows.Foundation.Collections;
using Windows.Storage;

// To learn more about WinUI, the WinUI project structure,
// and more about our project templates, see: http://aka.ms/winui-project-info.

namespace LiteClinic.Views
{
    /// <summary>
    /// An empty page that can be used on its own or navigated to within a Frame.
    /// </summary>
    public sealed partial class DashboardPage : Page
    {
        public DashboardViewModel ViewModel { get; set; }
        //private DispatcherTimer _dotTimer;
        //private int _dotCount = 0;
        private CancellationTokenSource _cts = new();
        public DashboardPage()
        {
            InitializeComponent();
            ViewModel = new DashboardViewModel();
            this.DataContext = ViewModel;
            Loaded += async (s, e) =>
            {
                await ViewModel.InitializeAsync();
            };

        }

        protected override void OnNavigatedFrom(NavigationEventArgs e)
        {
            base.OnNavigatedFrom(e);

            if (DataContext is DashboardViewModel vm)
            {
                vm.OnNavigatedFrom();
            }
            //ShowStatus();
        }

        private async void ShowStatus()
        {
            // Initial status message
            var savedLang = ApplicationData.Current.LocalSettings.Values["SelectedLanguage"] as string ?? "en-US";
            string keyEN = "Load_Success";
            string keyAR = "Load_SuccessAR";

            string key = savedLang == "en-US" ? keyEN : keyAR;
            SolidColorBrush color = new SolidColorBrush(ColorHelper.FromArgb(255, 0, 0, 0));
            await InfoBarMessages.ShowStatusAsync(StatusInfoTextDashboard, key, color);
        }

        private async void DoctorStackPanel_DoubleTapped(object sender, DoubleTappedRoutedEventArgs e)
        {
            if (sender is FrameworkElement fe && fe.DataContext is DoctorWeeklySummary doctor)
            {
                ViewModel.IsLoadingPatients = true;

                ViewModel.StartDots();   // Start the dot animation

                await ChangePatientStatus(doctor);

                ViewModel.StopDots(); // Stop the dot animation

                ViewModel.IsLoadingPatients = false;

            }
        }

        private async Task ChangePatientStatus(DoctorWeeklySummary doctor)
        {
            try
            {
                if (DataContext is DashboardViewModel vm)
                {


                    vm.SelectedDoctorName = string.Empty;

                    vm.SelectedDoctorSpecialty = string.Empty;

                    vm.SelectedDoctorId = doctor.DoctorId;
                    vm.SelectedDoctorDate = doctor.AppointmentDate;

                    // Optional: Small delay to ensure UI updates before filtering
                    await Task.Delay(500, _cts.Token);
                   
                    // For UI update, reset the metrics before recalculating

                    await vm.FilterAppointmentsByDoctor(doctor.DoctorId, doctor.AppointmentDate);

                    // Optional: Small delay to ensure UI updates before filtering
                    await Task.Delay(500, _cts.Token);

                    //await vm.CalculateSummaryMetricsByDoctor(doctor.DoctorId, doctor.AppointmentDate);

                    vm.SelectedDoctorName = doctor.DoctorName;

                    vm.SelectedDoctorSpecialty = doctor.DoctorSpecialty;
                    if (vm.IsListVisible)
                    {
                        return;
                    }
                    else
                    {
                        vm.IsListVisible = true;                    
                    }
                }
            }
            catch (TaskCanceledException)
            {
                Logger.LogInfo($"{this.GetType().Name} - Filter service task was canceled.");
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, $"Unexpected error in {this.GetType().Name} Filters service.");
            }
        }
        

        private async void RadioButton_Tapped(object sender, RoutedEventArgs e)
        {
            if (sender is RadioButton rb && rb.DataContext is ScheduledAppointmentDisplay patient)
            {
                if (DataContext is DashboardViewModel vm)
                {
                    vm.IsLoadingPatients = true;
                    vm.SelectedDisplayPatient = patient; // Needed to get selected Patient

                    vm.StartDots();   // Start the dot animation
                    //vm.IsTotalVisible = false;
                    await vm.SetAppointmentStatus();

                    // Refresh the patient list to reflect changes
                    //await vm.LoadDisplayAppointmentsAsync();

                    if (vm.IsListVisible)
                    {
                        vm.IsListVisible = false;

                    }

                    await vm.FilterAppointmentsByDoctor(vm.SelectedDoctorId, vm.SelectedDoctorDate);

                    //await vm.CalculateSummaryMetricsByDoctor(vm.SelectedDoctorId, vm.SelectedDoctorDate);

                    vm.IsListVisible = true;
                    //vm.IsTotalVisible = true;

                    vm.StopDots();
                    vm.IsLoadingPatients = false;

                    //vm.LoadGroupedSummaries();
                    //await vm.RefreshDashboardAsync();                    
                }
            }
        }
    
    }
}
