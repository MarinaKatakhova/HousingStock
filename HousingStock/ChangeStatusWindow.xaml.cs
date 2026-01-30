using System;
using System.Data.SqlClient;
using System.Windows;
using System.Windows.Controls;

namespace HousingStock
{
    public partial class ChangeStatusWindow : Window
    {
        private string connectionString = "Data Source=(local);Initial Catalog=Housing_stock;Integrated Security=True";
        private EmployeeApplicationsPage.EmployeeApplication application;

        public ChangeStatusWindow(EmployeeApplicationsPage.EmployeeApplication selectedApplication)
        {
            InitializeComponent();
            application = selectedApplication;
            LoadApplicationInfo();
            StatusComboBox.SelectedIndex = 0;
        }

        private void LoadApplicationInfo()
        {
            ApplicationInfoText.Text = $"Заявка #{application.Id}\n" +
                                     $"Адрес: {application.Address}\n" +
                                     $"Текущий статус: {application.Status}";
        }

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            if (StatusComboBox.SelectedItem == null)
            {
                MessageBox.Show("Выберите новый статус", "Внимание",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            string newStatus = (StatusComboBox.SelectedItem as ComboBoxItem)?.Content.ToString();
            string comment = CommentBox.Text.Trim();

            try
            {
                UpdateApplicationStatus(newStatus, comment);
                DialogResult = true;
                this.Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка обновления статуса: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void UpdateApplicationStatus(string newStatus, string comment)
        {
            using (SqlConnection connection = new SqlConnection(connectionString))
            {
                connection.Open();

                string query = @"
                    UPDATE Applications 
                    SET Status = @Status,
                        CompleteDate = CASE WHEN @Status = 'Завершена' THEN GETDATE() ELSE CompleteDate END
                    WHERE ID = @Id";

                using (SqlCommand command = new SqlCommand(query, connection))
                {
                    command.Parameters.AddWithValue("@Id", application.Id);
                    command.Parameters.AddWithValue("@Status", newStatus);

                    // В реальном приложении можно добавить запись комментария в отдельную таблицу

                    int rowsAffected = command.ExecuteNonQuery();

                    if (rowsAffected == 0)
                    {
                        throw new Exception("Заявка не найдена в базе данных");
                    }
                }
            }
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            this.Close();
        }
    }
}