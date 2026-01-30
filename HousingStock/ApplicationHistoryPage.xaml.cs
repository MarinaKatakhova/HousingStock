using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace HousingStock
{
    public partial class ApplicationHistoryPage : Page
    {
        private string connectionString = "Data Source=(local);Initial Catalog=Housing_stock;Integrated Security=True";
        private List<string> executors;

        public class ApplicationHistory
        {
            public int ApplicationID { get; set; }
            public string Address { get; set; }
            public string ApplicantName { get; set; }
            public string Phone { get; set; }
            public string Status { get; set; }
            public string EmployeeName { get; set; }
            public DateTime CreateDate { get; set; }
            public DateTime? CompleteDate { get; set; }
            public int? DaysToComplete { get; set; }
            public string Description { get; set; }
        }

        public ApplicationHistoryPage()
        {
            InitializeComponent();
            Loaded += ApplicationHistoryPage_Loaded;
        }

        private void ApplicationHistoryPage_Loaded(object sender, RoutedEventArgs e)
        {
            LoadAllApplications();
            LoadExecutors();
        }

        private void LoadAllApplications()
        {
            try
            {
                List<ApplicationHistory> applications = new List<ApplicationHistory>();

                using (SqlConnection connection = new SqlConnection(connectionString))
                {
                    connection.Open();

                    // Исправленный запрос: используем поле AssignedEmployee как исполнителя
                    string query = @"
                        SELECT 
                            ID AS ApplicationID,
                            Address,
                            ApplicantName,
                            Phone,
                            Status,
                            AssignedEmployee AS EmployeeName,
                            CreateDate,
                            CompleteDate,
                            DATEDIFF(DAY, CreateDate, ISNULL(CompleteDate, GETDATE())) AS DaysToComplete,
                            Description
                        FROM Applications 
                        ORDER BY CreateDate DESC";

                    using (SqlCommand command = new SqlCommand(query, connection))
                    using (SqlDataReader reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            ApplicationHistory app = new ApplicationHistory
                            {
                                ApplicationID = reader.GetInt32(reader.GetOrdinal("ApplicationID")),
                                Address = reader["Address"].ToString(),
                                ApplicantName = reader["ApplicantName"].ToString(),
                                Phone = reader["Phone"].ToString(),
                                Status = reader["Status"].ToString(),
                                CreateDate = reader.GetDateTime(reader.GetOrdinal("CreateDate")),
                                Description = reader["Description"].ToString()
                            };

                            // Обработка EmployeeName (может быть NULL)
                            int employeeNameOrdinal = reader.GetOrdinal("EmployeeName");
                            if (!reader.IsDBNull(employeeNameOrdinal))
                            {
                                app.EmployeeName = reader["EmployeeName"].ToString();
                            }
                            else
                            {
                                app.EmployeeName = "Не назначен";
                            }

                            // Обработка CompleteDate (может быть NULL)
                            int completeDateOrdinal = reader.GetOrdinal("CompleteDate");
                            if (!reader.IsDBNull(completeDateOrdinal))
                            {
                                app.CompleteDate = reader.GetDateTime(completeDateOrdinal);
                            }

                            // Обработка DaysToComplete (может быть NULL)
                            int daysOrdinal = reader.GetOrdinal("DaysToComplete");
                            if (!reader.IsDBNull(daysOrdinal))
                            {
                                app.DaysToComplete = reader.GetInt32(daysOrdinal);
                            }

                            applications.Add(app);
                        }
                    }
                }

                HistoryList.ItemsSource = applications;
                StatusText.Text = $"Загружено заявок: {applications.Count}";
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки заявок: {ex.Message}",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                StatusText.Text = "Ошибка загрузки данных";
            }
        }

        private void LoadExecutors()
        {
            try
            {
                executors = new List<string>();

                using (SqlConnection connection = new SqlConnection(connectionString))
                {
                    connection.Open();

                    // Получаем уникальных исполнителей (AssignedEmployee) из таблицы Applications
                    string query = @"
                        SELECT DISTINCT AssignedEmployee AS Executor
                        FROM Applications 
                        WHERE AssignedEmployee IS NOT NULL 
                        AND AssignedEmployee != ''
                        ORDER BY AssignedEmployee";

                    using (SqlCommand command = new SqlCommand(query, connection))
                    using (SqlDataReader reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            string executor = reader["Executor"].ToString();
                            if (!string.IsNullOrEmpty(executor))
                            {
                                executors.Add(executor);
                            }
                        }
                    }
                }

                // Если в базе нет данных, добавляем тестовые
                if (executors.Count == 0)
                {
                    executors.Add("Иванов И.И.");
                    executors.Add("Петров П.П.");
                    executors.Add("Сидоров С.С.");
                    executors.Add("Козлов К.К.");
                    executors.Add("Не назначен");
                }

                // Настраиваем ComboBox для отображения текста
                EmployeeCombo.ItemsSource = executors;
                EmployeeCombo.SelectedIndex = -1; // Сбрасываем выбор

                // Устанавливаем текст подсказки
                EmployeeCombo.Text = "Выберите исполнителя";
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки исполнителей: {ex.Message}",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);

                // Добавляем тестовые данные при ошибке
                executors = new List<string>
                {
                    "Иванов И.И.",
                    "Петров П.П.",
                    "Сидоров С.С.",
                    "Козлов К.К.",
                    "Не назначен"
                };

                EmployeeCombo.ItemsSource = executors;
                EmployeeCombo.SelectedIndex = -1;
                EmployeeCombo.Text = "Выберите исполнителя";
            }
        }

        private void ReportTypeCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            // Добавляем проверку на null для всех элементов
            if (ReportTypeCombo == null || EmployeeSearchPanel == null || AddressSearchPanel == null)
                return;

            try
            {
                if (ReportTypeCombo.SelectedIndex == 0) // Все заявки
                {
                    EmployeeSearchPanel.Visibility = Visibility.Collapsed;
                    AddressSearchPanel.Visibility = Visibility.Collapsed;
                    LoadAllApplications();
                }
                else if (ReportTypeCombo.SelectedIndex == 1) // По исполнителям
                {
                    EmployeeSearchPanel.Visibility = Visibility.Visible;
                    AddressSearchPanel.Visibility = Visibility.Collapsed;

                    // Сбрасываем выбор при переходе в этот режим
                    if (EmployeeCombo != null)
                    {
                        EmployeeCombo.SelectedIndex = -1;
                        EmployeeCombo.Text = "Выберите исполнителя";
                    }
                }
                else if (ReportTypeCombo.SelectedIndex == 2) // По адресам
                {
                    EmployeeSearchPanel.Visibility = Visibility.Collapsed;
                    AddressSearchPanel.Visibility = Visibility.Visible;

                    // Очищаем поле поиска при переходе на этот режим
                    if (AddressSearchBox != null)
                    {
                        AddressSearchBox.Text = "";
                        AddressSearchBox.Focus();
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при изменении типа отчета: {ex.Message}",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ShowEmployeeHistoryButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (EmployeeCombo == null || EmployeeCombo.SelectedIndex == -1)
                {
                    MessageBox.Show("Выберите исполнителя", "Внимание",
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                string selectedExecutor = EmployeeCombo.SelectedItem as string;
                if (!string.IsNullOrEmpty(selectedExecutor) && selectedExecutor != "Выберите исполнителя")
                {
                    if (selectedExecutor == "Не назначен")
                    {
                        LoadUnassignedApplications();
                    }
                    else
                    {
                        LoadExecutorApplications(selectedExecutor);
                    }
                }
                else
                {
                    MessageBox.Show("Выберите исполнителя из списка", "Внимание",
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки истории: {ex.Message}",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ShowAddressHistoryButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (AddressSearchBox == null || string.IsNullOrWhiteSpace(AddressSearchBox.Text))
                {
                    MessageBox.Show("Введите адрес для поиска", "Внимание",
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                LoadAddressApplications(AddressSearchBox.Text.Trim());
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки истории: {ex.Message}",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void AddressSearchBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                ShowAddressHistoryButton_Click(sender, e);
            }
        }

        private void LoadExecutorApplications(string executor)
        {
            try
            {
                List<ApplicationHistory> applications = new List<ApplicationHistory>();

                using (SqlConnection connection = new SqlConnection(connectionString))
                {
                    connection.Open();

                    // Фильтруем по полю AssignedEmployee (исполнителю)
                    string query = @"
                        SELECT 
                            ID AS ApplicationID,
                            Address,
                            ApplicantName,
                            Phone,
                            Status,
                            AssignedEmployee AS EmployeeName,
                            CreateDate,
                            CompleteDate,
                            DATEDIFF(DAY, CreateDate, ISNULL(CompleteDate, GETDATE())) AS DaysToComplete,
                            Description
                        FROM Applications 
                        WHERE AssignedEmployee = @Executor
                        ORDER BY CreateDate DESC";

                    using (SqlCommand command = new SqlCommand(query, connection))
                    {
                        command.Parameters.AddWithValue("@Executor", executor);

                        using (SqlDataReader reader = command.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                ApplicationHistory app = new ApplicationHistory
                                {
                                    ApplicationID = reader.GetInt32(reader.GetOrdinal("ApplicationID")),
                                    Address = reader["Address"].ToString(),
                                    ApplicantName = reader["ApplicantName"].ToString(),
                                    Phone = reader["Phone"].ToString(),
                                    Status = reader["Status"].ToString(),
                                    CreateDate = reader.GetDateTime(reader.GetOrdinal("CreateDate")),
                                    Description = reader["Description"].ToString()
                                };

                                // Обработка EmployeeName (может быть NULL)
                                int employeeNameOrdinal = reader.GetOrdinal("EmployeeName");
                                if (!reader.IsDBNull(employeeNameOrdinal))
                                {
                                    app.EmployeeName = reader["EmployeeName"].ToString();
                                }
                                else
                                {
                                    app.EmployeeName = "Не назначен";
                                }

                                int completeDateOrdinal = reader.GetOrdinal("CompleteDate");
                                if (!reader.IsDBNull(completeDateOrdinal))
                                {
                                    app.CompleteDate = reader.GetDateTime(completeDateOrdinal);
                                }

                                int daysOrdinal = reader.GetOrdinal("DaysToComplete");
                                if (!reader.IsDBNull(daysOrdinal))
                                {
                                    app.DaysToComplete = reader.GetInt32(daysOrdinal);
                                }

                                applications.Add(app);
                            }
                        }
                    }
                }

                HistoryList.ItemsSource = applications;
                StatusText.Text = $"Заявок у исполнителя {executor}: {applications.Count}";
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки заявок исполнителя: {ex.Message}",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                StatusText.Text = "Ошибка загрузки данных";
            }
        }

        private void LoadUnassignedApplications()
        {
            try
            {
                List<ApplicationHistory> applications = new List<ApplicationHistory>();

                using (SqlConnection connection = new SqlConnection(connectionString))
                {
                    connection.Open();

                    // Заявки без назначенного исполнителя
                    string query = @"
                        SELECT 
                            ID AS ApplicationID,
                            Address,
                            ApplicantName,
                            Phone,
                            Status,
                            AssignedEmployee AS EmployeeName,
                            CreateDate,
                            CompleteDate,
                            DATEDIFF(DAY, CreateDate, ISNULL(CompleteDate, GETDATE())) AS DaysToComplete,
                            Description
                        FROM Applications 
                        WHERE AssignedEmployee IS NULL OR AssignedEmployee = ''
                        ORDER BY CreateDate DESC";

                    using (SqlCommand command = new SqlCommand(query, connection))
                    using (SqlDataReader reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            ApplicationHistory app = new ApplicationHistory
                            {
                                ApplicationID = reader.GetInt32(reader.GetOrdinal("ApplicationID")),
                                Address = reader["Address"].ToString(),
                                ApplicantName = reader["ApplicantName"].ToString(),
                                Phone = reader["Phone"].ToString(),
                                Status = reader["Status"].ToString(),
                                CreateDate = reader.GetDateTime(reader.GetOrdinal("CreateDate")),
                                Description = reader["Description"].ToString()
                            };

                            app.EmployeeName = "Не назначен";

                            int completeDateOrdinal = reader.GetOrdinal("CompleteDate");
                            if (!reader.IsDBNull(completeDateOrdinal))
                            {
                                app.CompleteDate = reader.GetDateTime(completeDateOrdinal);
                            }

                            int daysOrdinal = reader.GetOrdinal("DaysToComplete");
                            if (!reader.IsDBNull(daysOrdinal))
                            {
                                app.DaysToComplete = reader.GetInt32(daysOrdinal);
                            }

                            applications.Add(app);
                        }
                    }
                }

                HistoryList.ItemsSource = applications;
                StatusText.Text = $"Заявок без исполнителя: {applications.Count}";
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки заявок без исполнителя: {ex.Message}",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                StatusText.Text = "Ошибка загрузки данных";
            }
        }

        private void LoadAddressApplications(string address)
        {
            try
            {
                List<ApplicationHistory> applications = new List<ApplicationHistory>();

                using (SqlConnection connection = new SqlConnection(connectionString))
                {
                    connection.Open();

                    string query = @"
                        SELECT 
                            ID AS ApplicationID,
                            Address,
                            ApplicantName,
                            Phone,
                            Status,
                            AssignedEmployee AS EmployeeName,
                            CreateDate,
                            CompleteDate,
                            DATEDIFF(DAY, CreateDate, ISNULL(CompleteDate, GETDATE())) AS DaysToComplete,
                            Description
                        FROM Applications 
                        WHERE Address LIKE '%' + @Address + '%'
                        ORDER BY CreateDate DESC";

                    using (SqlCommand command = new SqlCommand(query, connection))
                    {
                        command.Parameters.AddWithValue("@Address", address);

                        using (SqlDataReader reader = command.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                ApplicationHistory app = new ApplicationHistory
                                {
                                    ApplicationID = reader.GetInt32(reader.GetOrdinal("ApplicationID")),
                                    Address = reader["Address"].ToString(),
                                    ApplicantName = reader["ApplicantName"].ToString(),
                                    Phone = reader["Phone"].ToString(),
                                    Status = reader["Status"].ToString(),
                                    CreateDate = reader.GetDateTime(reader.GetOrdinal("CreateDate")),
                                    Description = reader["Description"].ToString()
                                };

                                // Обработка EmployeeName (может быть NULL)
                                int employeeNameOrdinal = reader.GetOrdinal("EmployeeName");
                                if (!reader.IsDBNull(employeeNameOrdinal))
                                {
                                    app.EmployeeName = reader["EmployeeName"].ToString();
                                }
                                else
                                {
                                    app.EmployeeName = "Не назначен";
                                }

                                int completeDateOrdinal = reader.GetOrdinal("CompleteDate");
                                if (!reader.IsDBNull(completeDateOrdinal))
                                {
                                    app.CompleteDate = reader.GetDateTime(completeDateOrdinal);
                                }

                                int daysOrdinal = reader.GetOrdinal("DaysToComplete");
                                if (!reader.IsDBNull(daysOrdinal))
                                {
                                    app.DaysToComplete = reader.GetInt32(daysOrdinal);
                                }

                                applications.Add(app);
                            }
                        }
                    }
                }

                HistoryList.ItemsSource = applications;
                StatusText.Text = $"Заявок по адресу '{address}': {applications.Count}";
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки заявок по адресу: {ex.Message}",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                StatusText.Text = "Ошибка загрузки данных";
            }
        }

        private void RefreshButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // Сначала перезагружаем исполнителей
                LoadExecutors();

                // Затем загружаем заявки в зависимости от текущего режима
                if (ReportTypeCombo == null)
                {
                    LoadAllApplications();
                    MessageBox.Show("Данные обновлены", "Обновление",
                        MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }

                switch (ReportTypeCombo.SelectedIndex)
                {
                    case 0: // Все заявки
                        LoadAllApplications();
                        break;

                    case 1: // По исполнителям
                        if (EmployeeCombo != null && EmployeeCombo.SelectedIndex != -1)
                        {
                            string selectedExecutor = EmployeeCombo.SelectedItem as string;
                            if (!string.IsNullOrEmpty(selectedExecutor) && selectedExecutor != "Выберите исполнителя")
                            {
                                if (selectedExecutor == "Не назначен")
                                {
                                    LoadUnassignedApplications();
                                }
                                else
                                {
                                    LoadExecutorApplications(selectedExecutor);
                                }
                            }
                            else
                            {
                                LoadAllApplications();
                            }
                        }
                        else
                        {
                            LoadAllApplications();
                        }
                        break;

                    case 2: // По адресам
                        if (AddressSearchBox != null && !string.IsNullOrWhiteSpace(AddressSearchBox.Text))
                        {
                            LoadAddressApplications(AddressSearchBox.Text.Trim());
                        }
                        else
                        {
                            LoadAllApplications();
                        }
                        break;

                    default:
                        LoadAllApplications();
                        break;
                }

                MessageBox.Show("Данные обновлены", "Обновление",
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка обновления: {ex.Message}",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}