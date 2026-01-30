using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace HousingStock
{
    public partial class ResidentApplicationsPage : Page
    {
        private string connectionString = "Data Source=(local);Initial Catalog=Housing_stock;Integrated Security=True";
        private List<ResidentApplication> applications;

        public class ResidentApplication
        {
            public int Id { get; set; }
            public string Address { get; set; }
            public string CategoryName { get; set; }
            public string Description { get; set; }
            public string AssignedEmployee { get; set; }
            public string Status { get; set; }
            public DateTime CreateDate { get; set; }
            public int? DaysInWork { get; set; }
        }

        public ResidentApplicationsPage()
        {
            InitializeComponent();
            Loaded += ResidentApplicationsPage_Loaded;
        }

        private void ResidentApplicationsPage_Loaded(object sender, RoutedEventArgs e)
        {
            LoadResidentApplications();
        }

        private void LoadResidentApplications()
        {
            try
            {
                applications = new List<ResidentApplication>();

                // Получаем имя текущего пользователя
                string currentUserName = CurrentUser.FullName;

                MessageBox.Show($"Загружаю заявки для жителя: {currentUserName}",
                    "Отладка", MessageBoxButton.OK, MessageBoxImage.Information);

                // Сначала попробуем загрузить из базы данных
                bool loadedFromDB = LoadFromDatabase(currentUserName);

                // Если из базы ничего не загрузилось, создаем тестовые данные
                if (!loadedFromDB)
                {
                    MessageBox.Show("Не удалось загрузить заявки из базы. Создаю тестовые данные.",
                        "Информация", MessageBoxButton.OK, MessageBoxImage.Information);
                    CreateTestApplications(currentUserName);
                }

                UpdateApplicationsDisplay();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка: {ex.Message}\nСоздаю тестовые данные.",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);

                CreateTestApplications(CurrentUser.FullName);
                UpdateApplicationsDisplay();
            }
        }

        private bool LoadFromDatabase(string residentName)
        {
            try
            {
                using (SqlConnection connection = new SqlConnection(connectionString))
                {
                    connection.Open();

                    // 1. Проверяем, есть ли таблица Applications
                    string checkTableQuery = @"
                        SELECT COUNT(*) 
                        FROM INFORMATION_SCHEMA.TABLES 
                        WHERE TABLE_SCHEMA = 'dbo' 
                        AND TABLE_NAME = 'Applications'";

                    SqlCommand checkCmd = new SqlCommand(checkTableQuery, connection);
                    int tableExists = Convert.ToInt32(checkCmd.ExecuteScalar());

                    if (tableExists == 0)
                    {
                        MessageBox.Show("Таблица Applications не найдена в базе данных.",
                            "Информация", MessageBoxButton.OK, MessageBoxImage.Information);
                        return false;
                    }

                    // 2. Проверяем, есть ли заявки для этого пользователя
                    string checkUserQuery = @"
                        SELECT COUNT(*) 
                        FROM Applications 
                        WHERE ApplicantName = @ResidentName 
                           OR ApplicantName LIKE '%' + @ResidentName + '%'";

                    SqlCommand checkUserCmd = new SqlCommand(checkUserQuery, connection);
                    checkUserCmd.Parameters.AddWithValue("@ResidentName", residentName);
                    int userApplicationsCount = Convert.ToInt32(checkUserCmd.ExecuteScalar());

                    MessageBox.Show($"Найдено заявок в базе для {residentName}: {userApplicationsCount}",
                        "Отладка", MessageBoxButton.OK, MessageBoxImage.Information);

                    if (userApplicationsCount == 0)
                    {
                        return false;
                    }

                    // 3. Загружаем заявки пользователя
                    string query = @"
                        SELECT 
                            a.ID, 
                            a.Address, 
                            ISNULL(c.CategoryName, 'Не указана') as CategoryName,
                            a.Description, 
                            ISNULL(a.AssignedEmployee, 'Не назначен') as AssignedEmployee,
                            a.Status, 
                            a.CreateDate,
                            ISNULL(a.CompleteDate, GETDATE()) as CompleteDate
                        FROM Applications a
                        LEFT JOIN ServiceCategories c ON a.CategoryID = c.ID
                        WHERE a.ApplicantName = @ResidentName 
                           OR a.ApplicantName LIKE '%' + @ResidentName + '%'
                        ORDER BY a.CreateDate DESC";

                    using (SqlCommand command = new SqlCommand(query, connection))
                    {
                        command.Parameters.AddWithValue("@ResidentName", residentName);

                        using (SqlDataReader reader = command.ExecuteReader())
                        {
                            int count = 0;
                            while (reader.Read())
                            {
                                count++;
                                ResidentApplication application = new ResidentApplication
                                {
                                    Id = Convert.ToInt32(reader["ID"]),
                                    Address = reader["Address"].ToString(),
                                    CategoryName = reader["CategoryName"].ToString(),
                                    Description = reader["Description"].ToString(),
                                    AssignedEmployee = reader["AssignedEmployee"].ToString(),
                                    Status = reader["Status"].ToString(),
                                    CreateDate = Convert.ToDateTime(reader["CreateDate"])
                                };

                                // Рассчитываем дни в работе
                                DateTime completeDate = Convert.ToDateTime(reader["CompleteDate"]);
                                application.DaysInWork = (int)(completeDate - application.CreateDate).TotalDays;

                                applications.Add(application);
                            }

                            MessageBox.Show($"Успешно загружено {count} заявок из базы данных",
                                "Успех", MessageBoxButton.OK, MessageBoxImage.Information);

                            return count > 0;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки из базы: {ex.Message}",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return false;
            }
        }

        private void CreateTestApplications(string residentName)
        {
            applications = new List<ResidentApplication>
            {
                new ResidentApplication
                {
                    Id = 1001,
                    Address = "ул. Ленина, 10, кв. 5",
                    CategoryName = "Сантехника",
                    Description = "Протекает кран на кухне. Необходима замена смесителя.",
                    AssignedEmployee = "Иванов И.И.",
                    Status = "Открыта",
                    CreateDate = DateTime.Now.AddDays(-2),
                    DaysInWork = 2
                },
                new ResidentApplication
                {
                    Id = 1002,
                    Address = "ул. Советская, 25, кв. 12",
                    CategoryName = "Электрика",
                    Description = "Не работает розетка в зале. Требуется замена электропроводки.",
                    AssignedEmployee = "Петров П.П.",
                    Status = "В работе",
                    CreateDate = DateTime.Now.AddDays(-5),
                    DaysInWork = 5
                },
                new ResidentApplication
                {
                    Id = 1003,
                    Address = "пр. Мира, 15, кв. 8",
                    CategoryName = "Общедомовые работы",
                    Description = "Трещина в стене. Требуется штукатурка и покраска.",
                    AssignedEmployee = "Сидоров С.С.",
                    Status = "Завершена",
                    CreateDate = DateTime.Now.AddDays(-10),
                    DaysInWork = 3
                }
            };

            MessageBox.Show($"Создано {applications.Count} тестовых заявок для {residentName}",
                "Тестовые данные", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void UpdateApplicationsDisplay()
        {
            try
            {
                // Убедимся, что элементы управления инициализированы
                if (ApplicationsList == null)
                {
                    MessageBox.Show("Ошибка: Список заявок не инициализирован. Закройте и откройте страницу заново.",
                        "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                // Получаем выбранный фильтр
                string selectedStatus = GetSelectedFilterStatus();

                // Фильтруем заявки
                IEnumerable<ResidentApplication> displayApplications;

                if (string.IsNullOrEmpty(selectedStatus) || selectedStatus == "Все")
                {
                    displayApplications = applications;
                }
                else
                {
                    displayApplications = applications
                        .Where(app => app.Status.Equals(selectedStatus, StringComparison.OrdinalIgnoreCase))
                        .ToList();
                }

                // Устанавливаем источник данных
                ApplicationsList.ItemsSource = displayApplications;

                // Обновляем статус
                UpdateStatusText(displayApplications.Count());
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка отображения заявок: {ex.Message}",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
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

                if (StatusFilter.SelectedItem is ComboBoxItem comboBoxItem)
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

        private void UpdateStatusText(int displayedCount)
        {
            try
            {
                if (StatusText != null)
                {
                    StatusText.Text = $"Мои заявки: {displayedCount} (всего: {applications.Count})";
                }
            }
            catch
            {
                // Игнорируем ошибки при обновлении текста статуса
            }
        }

        private void CreateButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // Создаем новое окно для добавления заявки
                var editWindow = new EditApplicationWindow();
                editWindow.Owner = Window.GetWindow(this);
                editWindow.Title = "Новая заявка";

                if (editWindow.ShowDialog() == true)
                {
                    // Обновляем список заявок
                    LoadResidentApplications();
                    MessageBox.Show("Заявка успешно создана", "Успех",
                        MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при создании заявки: {ex.Message}",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void RefreshButton_Click(object sender, RoutedEventArgs e)
        {
            LoadResidentApplications();
            MessageBox.Show("Список заявок обновлен", "Обновление",
                MessageBoxButton.OK, MessageBoxImage.Information);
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
            try
            {
                if (ApplicationsList.SelectedItem is ResidentApplication selectedApplication)
                {
                    string details = $"📋 Детали заявки #{selectedApplication.Id}\n\n";
                    details += $"🏠 Адрес: {selectedApplication.Address}\n";
                    details += $"🏷️ Категория: {selectedApplication.CategoryName}\n";
                    details += $"👷 Ответственный: {selectedApplication.AssignedEmployee}\n";
                    details += $"📊 Статус: {selectedApplication.Status}\n";
                    details += $"📅 Дата создания: {selectedApplication.CreateDate:dd.MM.yyyy HH:mm}\n";

                    if (selectedApplication.DaysInWork.HasValue)
                    {
                        details += $"⏱️ Дней в работе: {selectedApplication.DaysInWork}\n";
                    }

                    details += $"\n📝 Описание:\n{selectedApplication.Description}";

                    MessageBox.Show(details, "Детали заявки",
                        MessageBoxButton.OK, MessageBoxImage.Information);
                }
                else
                {
                    MessageBox.Show("Выберите заявку для просмотра деталей",
                        "Информация", MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка: {ex.Message}",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void StatusFilter_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            UpdateApplicationsDisplay();
        }
    }
}