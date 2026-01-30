using System.Windows;
using System.Windows.Controls;

namespace HousingStock
{
    public partial class EmployeeMainWindow : Window
    {
        public EmployeeMainWindow()
        {
            InitializeComponent();
            UserNameText.Text = CurrentUser.FullName;
            LoadMyApplications();
        }

        private void LoadMyApplications()
        {
            var page = new Page();
            var textBlock = new TextBlock
            {
                Text = $"Добро пожаловать, {CurrentUser.FullName}!\nВы вошли как сотрудник.\n\n" +
                      "Ваши заявки:\n" +
                      "1. Заявка #45 - ул. Ленина, 10 (В работе)\n" +
                      "2. Заявка #42 - пр. Мира, 15 (Открыта)\n" +
                      "3. Заявка #38 - ул. Советская, 25 (Завершена)\n\n" +
                      "Всего заявок: 3\nВыполнено: 1\nВ работе: 2",
                FontSize = 16,
                TextWrapping = TextWrapping.Wrap,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            page.Content = textBlock;
            MainFrame.Navigate(page);
        }

        private void MyApplicationsButton_Click(object sender, RoutedEventArgs e)
        {
            // Фильтруем заявки только для текущего сотрудника
            var applicationsPage = new ApplicationsPage();
            MainFrame.Navigate(applicationsPage);
        }

        private void WorkScheduleButton_Click(object sender, RoutedEventArgs e)
        {
            var page = new Page();
            var textBlock = new TextBlock
            {
                Text = "Ваш график работ:\n\n" +
                      "Понедельник: 9:00-18:00\n" +
                      "Вторник: 9:00-18:00\n" +
                      "Среда: 9:00-18:00\n" +
                      "Четверг: 9:00-18:00\n" +
                      "Пятница: 9:00-17:00\n\n" +
                      "Текущие задачи:\n" +
                      "1. Ремонт крана - ул. Ленина, 10\n" +
                      "2. Замена розетки - пр. Мира, 15",
                FontSize = 16,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            page.Content = textBlock;
            MainFrame.Navigate(page);
        }

        private void ChangeStatusButton_Click(object sender, RoutedEventArgs e)
        {
            MessageBox.Show("Для изменения статуса заявки:\n" +
                           "1. Выберите заявку в списке\n" +
                           "2. Нажмите 'Редактировать'\n" +
                           "3. Измените статус на 'Завершена'",
                           "Изменение статуса заявки",
                           MessageBoxButton.OK,
                           MessageBoxImage.Information);
        }

        private void LogoutButton_Click(object sender, RoutedEventArgs e)
        {
            var result = MessageBox.Show(
                "Вы действительно хотите выйти из системы?",
                "Подтверждение выхода",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (result == MessageBoxResult.Yes)
            {
                CurrentUser.Clear();
                var loginWindow = new LoginWindow();
                loginWindow.Show();
                this.Close();
            }
        }
    }
}