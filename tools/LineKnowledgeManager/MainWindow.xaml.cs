using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using LineKnowledgeManager.Models;

namespace LineKnowledgeManager;

public partial class MainWindow : Window
{
    public MainViewModel ViewModel { get; } = new();

    public MainWindow()
    {
        InitializeComponent();
        DataContext = ViewModel;
        Loaded += MainWindow_Loaded;
    }

    private async void MainWindow_Loaded(object sender, RoutedEventArgs e)
    {
        try
        {
            await ViewModel.LoadAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "載入工作區失敗", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async void ImportButton_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new Microsoft.Win32.OpenFileDialog
        {
            Title = "選擇 LINE 群組 TXT",
            Filter = "文字檔案 (*.txt)|*.txt|所有檔案 (*.*)|*.*",
            Multiselect = true,
            CheckFileExists = true,
        };

        if (dialog.ShowDialog(this) != true)
        {
            return;
        }

        try
        {
            await ViewModel.ImportFilesAsync(dialog.FileNames);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "匯入失敗", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void ClearSearchButton_Click(object sender, RoutedEventArgs e)
    {
        ViewModel.SearchText = string.Empty;
        SearchBox.Focus();
    }

    private async void CreateTopicButton_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            await ViewModel.CreateTopicAsync(TopicNameBox.Text, GetSelectedMessages());
            TopicNameBox.Clear();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "建立主題失敗", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void AllMessagesButton_Click(object sender, RoutedEventArgs e)
    {
        TopicsListBox.UnselectAll();
        ViewModel.ClearTopicFilter();
    }

    private void UnassignedButton_Click(object sender, RoutedEventArgs e)
    {
        TopicsListBox.UnselectAll();
        ViewModel.SetUnassignedFilter();
    }

    private void TopicsListBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (TopicsListBox.SelectedItem is TopicRecord topic)
        {
            ViewModel.SetTopicFilter(topic);
        }
    }

    private void MessagesListBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        ViewModel.SelectedMessage = MessagesListBox.SelectedItem as MessageRecord;
    }

    private async void GenerateDraftButton_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            await ViewModel.GenerateDraftAsync(GetSelectedMessages());
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "產生草稿失敗", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async void SaveCardButton_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            await ViewModel.SaveCardAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "儲存卡片失敗", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async void SaveWorkspaceButton_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            await ViewModel.SaveAsync();
            MessageBox.Show(this, "工作區已儲存。", "完成", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "儲存工作區失敗", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async void SearchLawButton_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            await ViewModel.SearchLawAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "法規搜尋失敗", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void OpenLawPortalButton_Click(object sender, RoutedEventArgs e)
    {
        OpenUrl("https://law.moj.gov.tw/");
    }

    private void LawResultsListBox_MouseDoubleClick(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        if (LawResultsListBox.SelectedItem is SearchResultRecord result && Uri.TryCreate(result.Url, UriKind.Absolute, out _))
        {
            OpenUrl(result.Url);
        }
    }

    private IReadOnlyList<MessageRecord> GetSelectedMessages()
    {
        return MessagesListBox.SelectedItems.Cast<MessageRecord>().ToList();
    }

    private static void OpenUrl(string url)
    {
        Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
    }
}
