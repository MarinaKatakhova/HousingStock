using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace HousingStock
{
    public partial class EmployeeApplicationsPage : Page
    {
        private string connectionString = "Data Source=(local);Initial Catalog=Housing_stock;Integrated Security=True";
        private List<EmployeeApplication> applications;

        public class EmployeeApplication
        {
            public int Id { get; set; }
            public string Address { get; set; }
            public string ApplicantName { get; set; }
            public string Phone { get; set; }
            public string Description { get; set; }
            public string Status { get; set; }
            public DateTime CreateDate { get; set; }
            public DateTime? CompleteDate { get; set; }
            public string AssignedEmployee { get; set; }
            public string CategoryName { get; set; }
            public int? DaysInWork { get; set; }
        }

        public EmployeeApplicationsPage()
        {
            InitializeComponent();
            Loaded += EmployeeApplicationsPage_Loaded;
        }

        private void EmployeeApplicationsPage_Loaded(object sender, RoutedEventArgs e)
        {
            LoadMyApplications();
        }

        private void LoadMyApplications()
        {
            try
            {
                applications = new List<EmployeeApplication>();

                using (SqlConnection connection = new SqlConnection(connectionString))
                {
                    connection.Open();

                    // Получаем заявки, где сотрудник является ответственным
                    string query = @"
                        SELECT 
                            a.ID, 
                            a.Address, 
                            a.ApplicantName, 
                            a.Phone, 
                            a.Description, 
                            a.Status, 
                            a.CreateDate, 
                            a.CompleteDate,
                            a.AssignedEmployee,
                            c.CategoryName,
                            DATEDIFF(DAY, a.CreateDate, ISNULL(a.CompleteDate, GETDATE())) as DaysInWork
                        FROM Applications a
                        LEFT JOIN ServiceCategories c ON a.CategoryID = c.ID
                        WHERE a.Responsible LIKE '%' + @EmployeeName + '%'
                           OR a.AssignedEmployee LIKE '%' + @EmployeeName + '%'
                        ORDER BY a.CreateDate DESC";

                    using (SqlCommand command = new SqlCommand(query, connection))
                    {
                        // Используем имя текущего пользователя для поиска его заявок
                        command.Parameters.AddWithValue("@EmployeeName", CurrentUser.FullName);

                        using (SqlDataReader reader = command.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                EmployeeApplication application = new EmployeeApplication
                                {
                                    Id = reader["ID"] != DBNull.Value ? Convert.ToInt32(reader["ID"]) : 0,
                                    Address = reader["Address"] != DBNull.Value ? reader["Address"].ToString() : "Не указан",
                                    ApplicantName = reader["ApplicantName"] != DBNull.Value ? reader["ApplicantName"].ToString() : "Неизвестно",
                                    Phone = reader["Phone"] != DBNull.Value ? reader["Phone"].ToString() : "Не указан",
                                    Description = reader["Description"] != DBNull.Value ? reader["Description"].ToString() : "Нет описания",
                                    Status = reader["Status"] != DBNull.Value ? reader["Status"].ToString() : "Открыта",
                                    AssignedEmployee = reader["AssignedEmployee"] != DBNull.Value ? reader["AssignedEmployee"].ToString() : "Не назначен",
                                    CategoryName = reader["CategoryName"] != DBNull.Value ? reader["CategoryName"].ToString() : "Не указана"
                                };

                                if (reader["CreateDate"] != DBNull.Value)
                                {
                                    application.CreateDate = Convert.ToDateTime(reader["CreateDate"]);
                                }
                                else
                                {
                                    application.CreateDate = DateTime.Now;
                                }

                                if (reader["CompleteDate"] != DBNull.Value)
                                {
                                    application.CompleteDate = Convert.ToDateTime(reader["CompleteDate"]);
                                }

                                if (reader["DaysInWork"] != DBNull.Value)
                                {
                                    application.DaysInWork = Convert.ToInt32(reader["DaysInWork"]);
                                }

                                applications.Add(application);
                            }
                        }
                    }
                }

                UpdateApplicationsDisplay();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки заявок: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void UpdateApplicationsDisplay()
        {
            try
            {
                string selectedStatus = GetSelectedFilterStatus();

                if (string.IsNullOrEmpty(selectedStatus) || selectedStatus == "Все")
                {
                    ApplicationsList.ItemsSource = applications;
                }
                else
                {
                    var filteredApplications = applications
                        .Where(app => app.Status == selectedStatus)
                        .ToList();

                    ApplicationsList.ItemsSource = filteredApplications;
                }

                UpdateStatusText();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка обновления отображения: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private string GetSelectedFilterStatus()
        {
            try
            {
                if (StatusFilter == null || StatusFilter.SelectedItem == null)
                {
                    return "Все";
                }

                var selectedItem = StatusFilter.SelectedItem;
                if (selectedItem is ComboBoxItem comboBoxItem)
                {
                    return comboBoxItem.Content?.ToString() ?? "Все";
                }

                return "Все";
            }
            catch
            {
                return "Все";
            }
        }

        private void UpdateStatusText()
        {
            try
            {
                var displayedItems = ApplicationsList?.ItemsSource as IEnumerable<EmployeeApplication>;
                int displayedCount = displayedItems?.Count() ?? applications.Count;
                int totalCount = applications.Count;

                if (StatusText != null)
                {
                    StatusText.Text = $"Показано: {displayedCount} из {totalCount} заявок";
                }
            }
            catch
            {
                if (StatusText != null)
                {
                    StatusText.Text = "Ошибка обновления статуса";
                }
            }
        }

        private void RefreshButton_Click(object sender, RoutedEventArgs e)
        {
            LoadMyApplications();
            MessageBox.Show("Список заявок обновлен", "Обновление",
                MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void ChangeStatusButton_Click(object sender, RoutedEventArgs e)
        {
            var selectedApplication = ApplicationsList.SelectedItem as EmployeeApplication;
            if (selectedApplication == null)
            {
                MessageBox.Show("Выберите заявку для изменения статуса", "Внимание",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var statusWindow = new ChangeStatusWindow(selectedApplication);
            statusWindow.Owner = Window.GetWindow(this);

            if (statusWindow.ShowDialog() == true)
            {
                LoadMyApplications();
            }
        }

        private void ViewDetailsButton_Click(object sender, RoutedEventArgs e)
        {
            ShowApplicationDetails();
        }

        private void ApplicationsList_MouseDoubleClick(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            ShowApplicationDetails();
        }

        private void ShowApplicationDetails()
        {
            var selectedApplication = ApplicationsList.SelectedItem as EmployeeApplication;
            if (selectedApplication != null)
            {
                MessageBox.Show(
                    $"Детали заявки #{selectedApplication.Id}\n\n" +
                    $"Адрес: {selectedApplication.Address}\n" +
                    $"Заявитель: {selectedApplication.ApplicantName}\n" +
                    $"Телефон: {selectedApplication.Phone}\n" +
                    $"Категория: {selectedApplication.CategoryName}\n" +
                    $"Статус: {selectedApplication.Status}\n" +
                    $"Дата создания: {selectedApplication.CreateDate:dd.MM.yyyy HH:mm}\n" +
                    (selectedApplication.CompleteDate.HasValue ?
                        $"Дата завершения: {selectedApplication.CompleteDate.Value:dd.MM.yyyy}\n" : "") +
                    (selectedApplication.DaysInWork.HasValue ?
                        $"Дней в работе: {selectedApplication.DaysInWork}\n" : "") +
                    $"Описание: {selectedApplication.Description}",
                    "Детали заявки",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
            }
        }

        private void StatusFilter_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            UpdateApplicationsDisplay();
        }
    }
}