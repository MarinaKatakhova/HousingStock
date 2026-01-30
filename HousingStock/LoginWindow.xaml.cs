using System;
using System.Data.SqlClient;
using System.Windows;
using System.Windows.Input;

namespace HousingStock
{
    public partial class LoginWindow : Window
    {
        private string connectionString = "Data Source=(local);Initial Catalog=Housing_stock;Integrated Security=True";

        public LoginWindow()
        {
            InitializeComponent();
            LoginTextBox.Focus();
        }

        private void LoginButton_Click(object sender, RoutedEventArgs e)
        {
            AuthenticateUser();
        }

        private void AuthenticateUser()
        {
            try
            {
                string login = LoginTextBox.Text.Trim();
                string password = PasswordBox.Password;

                if (string.IsNullOrEmpty(login))
                {
                    ShowError("Введите логин");
                    LoginTextBox.Focus();
                    return;
                }

                if (string.IsNullOrEmpty(password))
                {
                    ShowError("Введите пароль");
                    PasswordBox.Focus();
                    return;
                }

                LoginButton.Content = "Проверка...";
                LoginButton.IsEnabled = false;

                using (SqlConnection connection = new SqlConnection(connectionString))
                {
                    connection.Open();

                    string query = @"
                        SELECT u.UserID, u.FullName, r.RoleName 
                        FROM Users u 
                        INNER JOIN Roles r ON u.RoleID = r.RoleID
                        WHERE u.Login = @Login AND u.Password = @Password";

                    using (SqlCommand command = new SqlCommand(query, connection))
                    {
                        command.Parameters.AddWithValue("@Login", login);
                        command.Parameters.AddWithValue("@Password", password);

                        using (SqlDataReader reader = command.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                int userId = Convert.ToInt32(reader["UserID"]);
                                string fullName = reader["FullName"]?.ToString() ?? "Пользователь";
                                string roleName = reader["RoleName"]?.ToString() ?? "Пользователь";

                                CurrentUser.Initialize(userId, fullName, roleName);

                                OpenRoleSpecificWindow(userId, fullName, roleName);
                                this.Close();
                            }
                            else
                            {
                                ShowError("Неверный логин или пароль");
                                PasswordBox.Password = "";
                                PasswordBox.Focus();
                            }
                        }
                    }
                }
            }
            catch (SqlException ex)
            {
                ShowError($"Ошибка подключения к базе данных: {ex.Message}");
            }
            catch (Exception ex)
            {
                ShowError($"Ошибка: {ex.Message}");
            }
            finally
            {
                LoginButton.Content = "Войти";
                LoginButton.IsEnabled = true;
            }
        }

        private void OpenRoleSpecificWindow(int userId, string fullName, string roleName)
        {
            Window mainWindow;

            string cleanRoleName = roleName.Trim().ToLower();

            if (cleanRoleName == "administrator")
            {
                mainWindow = new AdminMainWindow();
                mainWindow.Title = $"Панель администратора - {fullName}";
            }
            else if (cleanRoleName == "руководитель" || cleanRoleName == "manager")
            {
                mainWindow = new ManagerMainWindow();
                mainWindow.Title = $"Панель руководителя - {fullName}";
            }
            else if (cleanRoleName == "employee")
            {
                mainWindow = new EmployeeMainWindow();
                mainWindow.Title = $"Панель сотрудника - {fullName}";
            }
            else if (cleanRoleName == "resident")
            {
                // Получаем RoleID для роли "resident"
                int roleId = GetRoleIdByRoleName(roleName);

                // Создаем объект пользователя для передачи в ResidentMainWindow
                var user = new Users
                {
                    UserID = userId,
                    FullName = fullName,
                    RoleID = roleId
                };

                mainWindow = new ResidentMainWindow(user);
                mainWindow.Title = $"Панель жителя - {fullName}";
            }
            else
            {
                MessageBox.Show($"Роль '{roleName}' не распознана. Используется общее окно.",
                    "Предупреждение", MessageBoxButton.OK, MessageBoxImage.Warning);

                mainWindow = new MainWindow();
                mainWindow.Title = $"Управляющая компания - {fullName}";
            }

            mainWindow.Show();
        }

        private int GetRoleIdByRoleName(string roleName)
        {
            try
            {
                using (SqlConnection connection = new SqlConnection(connectionString))
                {
                    connection.Open();
                    string query = "SELECT RoleID FROM Roles WHERE RoleName = @RoleName";
                    using (SqlCommand command = new SqlCommand(query, connection))
                    {
                        command.Parameters.AddWithValue("@RoleName", roleName);
                        var result = command.ExecuteScalar();
                        return result != null ? Convert.ToInt32(result) : 4; // 4 - предположительно ID для resident
                    }
                }
            }
            catch
            {
                return 4; // Значение по умолчанию для resident
            }
        }

        private void ShowError(string message)
        {
            ErrorText.Text = message;
            ErrorBorder.Visibility = Visibility.Visible;
        }

        private void LoginTextBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                PasswordBox.Focus();
            }
        }

        private void PasswordBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                AuthenticateUser();
            }
        }
    }

    public static class CurrentUser
    {
        public static int UserId { get; private set; }
        public static string FullName { get; private set; }
        public static string RoleName { get; private set; }
        public static bool IsAuthenticated { get; private set; }

        public static void Initialize(int userId, string fullName, string roleName)
        {
            UserId = userId;
            FullName = fullName;
            RoleName = roleName;
            IsAuthenticated = true;
        }

        public static void Clear()
        {
            UserId = 0;
            FullName = string.Empty;
            RoleName = string.Empty;
            IsAuthenticated = false;
        }
    }
}