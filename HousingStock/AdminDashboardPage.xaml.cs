using System;
using System.Data;
using System.Data.SqlClient;
using System.Windows;
using System.Windows.Controls;

namespace HousingStock
{
    public partial class AdminDashboardPage : Page
    {
        private string connectionString = "Data Source=(local);Initial Catalog=Housing_stock;Integrated Security=True";

        public AdminDashboardPage()
        {
            InitializeComponent();
            Loaded += AdminDashboardPage_Loaded;
        }

        private void AdminDashboardPage_Loaded(object sender, RoutedEventArgs e)
        {
            LoadStatistics();
            LoadHouses();
            LoadOwners();
            LoadPayments();
            LoadDebts();
            LoadApplications();
        }

        private void LoadStatistics()
        {
            try
            {
                using (SqlConnection connection = new SqlConnection(connectionString))
                {
                    connection.Open();

                    // Всего домов
                    string housesQuery = "SELECT COUNT(*) FROM Apartment";
                    SqlCommand housesCmd = new SqlCommand(housesQuery, connection);
                    TotalHousesText.Text = housesCmd.ExecuteScalar().ToString();

                    // Всего владельцев
                    string ownersQuery = "SELECT COUNT(*) FROM Owners";
                    SqlCommand ownersCmd = new SqlCommand(ownersQuery, connection);
                    TotalOwnersText.Text = ownersCmd.ExecuteScalar().ToString();

                    // Всего начислено
                    string accruedQuery = "SELECT ISNULL(SUM(Accrued), 0) FROM Payment";
                    SqlCommand accruedCmd = new SqlCommand(accruedQuery, connection);
                    object accruedResult = accruedCmd.ExecuteScalar();
                    double totalAccrued = accruedResult != DBNull.Value ? Convert.ToDouble(accruedResult) : 0;
                    TotalAccruedText.Text = $"{totalAccrued:C}";

                    // Всего оплачено
                    string paidQuery = "SELECT ISNULL(SUM([Paid for]), 0) FROM Payment";
                    SqlCommand paidCmd = new SqlCommand(paidQuery, connection);
                    object paidResult = paidCmd.ExecuteScalar();
                    double totalPaid = paidResult != DBNull.Value ? Convert.ToDouble(paidResult) : 0;
                    TotalPaidText.Text = $"{totalPaid:C}";

                    // Месячный доход
                    string incomeQuery = @"
                        SELECT ISNULL(SUM([Paid for]), 0) 
                        FROM Payment 
                        WHERE Period LIKE '%' + FORMAT(GETDATE(), 'MM.yyyy') + '%'";
                    SqlCommand incomeCmd = new SqlCommand(incomeQuery, connection);
                    object incomeResult = incomeCmd.ExecuteScalar();
                    double monthlyIncome = incomeResult != DBNull.Value ? Convert.ToDouble(incomeResult) : 0;
                    MonthlyIncomeText.Text = $"{monthlyIncome:C}";

                    // Общая задолженность
                    string debtQuery = "SELECT ISNULL(SUM(Water + [Electric power]), 0) FROM Debt";
                    SqlCommand debtCmd = new SqlCommand(debtQuery, connection);
                    object debtResult = debtCmd.ExecuteScalar();
                    double totalDebt = debtResult != DBNull.Value ? Convert.ToDouble(debtResult) : 0;
                    TotalDebtText.Text = $"{totalDebt:C}";

                    // Средний платеж
                    string avgPaymentQuery = "SELECT AVG([Paid for]) FROM Payment WHERE [Paid for] > 0";
                    SqlCommand avgPaymentCmd = new SqlCommand(avgPaymentQuery, connection);
                    object avgPaymentResult = avgPaymentCmd.ExecuteScalar();
                    double avgPayment = avgPaymentResult != DBNull.Value ? Convert.ToDouble(avgPaymentResult) : 0;
                    AveragePaymentText.Text = $"{avgPayment:C}";
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки статистики: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LoadHouses()
        {
            try
            {
                using (SqlConnection connection = new SqlConnection(connectionString))
                {
                    connection.Open();

                    string query = @"
                        SELECT 
                            [ID] as 'ID',
                            [Adress] as 'Адрес',
                            [Beginning] as 'Дата начала',
                            [Floors] as 'Этажи',
                            [Flats] as 'Квартиры',
                            [Year] as 'Год постройки',
                            [Area] as 'Площадь'
                        FROM Apartment";

                    SqlDataAdapter adapter = new SqlDataAdapter(query, connection);
                    DataTable dataTable = new DataTable();
                    adapter.Fill(dataTable);

                    HousesGrid.ItemsSource = dataTable.DefaultView;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки домов: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LoadOwners()
        {
            try
            {
                using (SqlConnection connection = new SqlConnection(connectionString))
                {
                    connection.Open();

                    string query = @"
                        SELECT 
                            o.[ID] as 'ID',
                            o.[Name_owner] as 'ФИО владельца',
                            o.[Flat] as 'Квартира',
                            o.[Phone number] as 'Телефон',
                            a.[Adress] as 'Адрес дома'
                        FROM Owners o
                        LEFT JOIN Apartment a ON o.[Adress] = a.[ID]";

                    SqlDataAdapter adapter = new SqlDataAdapter(query, connection);
                    DataTable dataTable = new DataTable();
                    adapter.Fill(dataTable);

                    OwnersGrid.ItemsSource = dataTable.DefaultView;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки владельцев: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LoadPayments()
        {
            try
            {
                using (SqlConnection connection = new SqlConnection(connectionString))
                {
                    connection.Open();

                    string query = @"
                        SELECT 
                            p.[ID] as 'ID',
                            o.[Name_owner] as 'Владелец',
                            p.[Period] as 'Период',
                            p.[Accrued] as 'Начислено',
                            p.[Paid for] as 'Оплачено',
                            CASE 
                                WHEN p.[Paid for] IS NULL OR p.[Paid for] = 0 THEN 'Не оплачено'
                                WHEN p.[Paid for] < p.[Accrued] THEN 'Частично оплачено'
                                ELSE 'Оплачено полностью'
                            END as 'Статус'
                        FROM Payment p
                        LEFT JOIN Owners o ON p.[ID_owner] = o.[ID]";

                    SqlDataAdapter adapter = new SqlDataAdapter(query, connection);
                    DataTable dataTable = new DataTable();
                    adapter.Fill(dataTable);

                    PaymentsGrid.ItemsSource = dataTable.DefaultView;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки платежей: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LoadDebts()
        {
            try
            {
                using (SqlConnection connection = new SqlConnection(connectionString))
                {
                    connection.Open();

                    string query = @"
                        SELECT 
                            d.[ID] as 'ID',
                            o.[Name_owner] as 'Владелец',
                            d.[Water] as 'Вода',
                            d.[Electric power] as 'Электричество',
                            ISNULL(d.[Water], 0) + ISNULL(d.[Electric power], 0) as 'Общая задолженность'
                        FROM Debt d
                        LEFT JOIN Owners o ON d.[ID_owner] = o.[ID]";

                    SqlDataAdapter adapter = new SqlDataAdapter(query, connection);
                    DataTable dataTable = new DataTable();
                    adapter.Fill(dataTable);

                    DebtsGrid.ItemsSource = dataTable.DefaultView;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки долгов: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LoadApplications()
        {
            try
            {
                using (SqlConnection connection = new SqlConnection(connectionString))
                {
                    connection.Open();

                    string query = @"
                        SELECT 
                            [ID] as 'ID',
                            [Address] as 'Адрес',
                            [ApplicantName] as 'Заявитель',
                            [Phone] as 'Телефон',
                            [Description] as 'Описание',
                            [Responsible] as 'Ответственный',
                            [Status] as 'Статус',
                            [CreateDate] as 'Дата создания',
                            [CompleteDate] as 'Дата завершения',
                            [Priority] as 'Приоритет'
                        FROM Applications";

                    SqlDataAdapter adapter = new SqlDataAdapter(query, connection);
                    DataTable dataTable = new DataTable();
                    adapter.Fill(dataTable);

                    ApplicationsGrid.ItemsSource = dataTable.DefaultView;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки заявок: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // Кнопки обновления для каждой вкладки
        private void RefreshHousesButton_Click(object sender, RoutedEventArgs e)
        {
            LoadHouses();
        }

        private void RefreshOwnersButton_Click(object sender, RoutedEventArgs e)
        {
            LoadOwners();
        }

        private void RefreshPaymentsButton_Click(object sender, RoutedEventArgs e)
        {
            LoadPayments();
        }

        private void RefreshDebtsButton_Click(object sender, RoutedEventArgs e)
        {
            LoadDebts();
        }

        private void RefreshApplicationsButton_Click(object sender, RoutedEventArgs e)
        {
            LoadApplications();
        }

        // Существующие методы
        private void CreateAccrualButton_Click(object sender, RoutedEventArgs e)
        {
            var window = new CreateAccrualWindow();
            window.Owner = Window.GetWindow(this);
            window.ShowDialog();
            LoadStatistics();
        }

        private void CreateScheduleButton_Click(object sender, RoutedEventArgs e)
        {
            var window = new CreateScheduleWindow();
            window.Owner = Window.GetWindow(this);
            window.ShowDialog();
        }

        private void ViewReportButton_Click(object sender, RoutedEventArgs e)
        {
            var page = new FinancialReportsPage();
            this.NavigationService.Navigate(page);
        }
    }
}