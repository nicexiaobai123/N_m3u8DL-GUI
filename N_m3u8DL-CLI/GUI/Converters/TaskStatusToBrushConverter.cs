using System;
using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;
using N_m3u8DL_CLI.GUI.Models;

namespace N_m3u8DL_CLI.GUI
{
    /// <summary>
    /// 将任务状态转换为相应的颜色画刷
    /// </summary>
    public class TaskStatusToBrushConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            Color selectedColor = Colors.Gray;

            if (value is DownloadTask.TaskStatus status)
            {
                switch (status)
                {
                    case DownloadTask.TaskStatus.Ready:
                        selectedColor = Colors.Gray;
                        break;
                    case DownloadTask.TaskStatus.Parsing:
                        selectedColor = Colors.Blue;
                        break;
                    case DownloadTask.TaskStatus.Downloading:
                        selectedColor = (Color)App.Current.Resources["PrimaryColor"];
                        break;
                    case DownloadTask.TaskStatus.Paused:
                        selectedColor = Colors.Orange;
                        break;
                    case DownloadTask.TaskStatus.Completed:
                        selectedColor = (Color)App.Current.Resources["SuccessColor"];
                        break;
                    case DownloadTask.TaskStatus.Failed:
                        selectedColor = (Color)App.Current.Resources["ErrorColor"];
                        break;
                    case DownloadTask.TaskStatus.Deleted:
                        selectedColor = Colors.Gray;
                        break;
                    default:
                        selectedColor = Colors.Gray;
                        break;
                }
            }

            // 如果参数指明只需要 Color 结构 (例如用来设定有半透明度的 Brush 背景)
            if (parameter != null && parameter.ToString() == "ColorOnly")
            {
                return selectedColor;
            }

            return new SolidColorBrush(selectedColor);
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}
