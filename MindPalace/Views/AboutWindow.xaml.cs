using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace MindPalace.Views
{
    /// <summary>
    /// Логика взаимодействия для AboutWindow.xaml
    /// </summary>
    public partial class AboutWindow : Window
    {
        public AboutWindow()
        {
            InitializeComponent();
            TopicText.Text = AppInfo.Topic;
            CollegeText.Text = AppInfo.College;
            StudentText.Text = AppInfo.StudentName;
            GroupText.Text = AppInfo.GroupName;
            YearText.Text = AppInfo.Year;
        }
    }
}
