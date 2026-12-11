using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using SuperReminder.Models;
using SuperReminder.ViewModels;

namespace SuperReminder
{
	/// <summary>
	///   Interaction logic for ReminderWindow.xaml
	/// </summary>
	public partial class ReminderWindow
	{
		private readonly ReminderWindowViewModel _viewModel;
		private readonly ReminderDispatcher _reminderDispatcher;

		public ReminderWindow(ReminderDispatcher reminderDispatcher)
		{
			InitializeComponent();
			_reminderDispatcher = reminderDispatcher;
			_viewModel = (ReminderWindowViewModel)DataContext;
			CloseAll += ReminderWindowCloseAll;
		}

		private static event ClossAllHandler CloseAll;
		private volatile static bool _isClossing;

		public static void ResetIsClosing()
		{
			_isClossing = false;
		}

		private void ReminderWindowCloseAll(object sender, EventArgs args)
		{
			if (sender != this)
			{
				Dispatcher.Invoke(DispatcherPriority.Normal, new Action(Close));
			}
		}

		private void ReminderWindowFormClosing(object sender, CancelEventArgs e)
		{
			if (CloseAll != null && !_isClossing)
			{
				_isClossing = true;
				CloseAll(this, null);
			}
		}

		public void AddReminder(ReminderInfo reminder)
		{
			Dispatcher.Invoke(DispatcherPriority.Normal, new Action(() => _viewModel.Reminders.Add(reminder)));
		}

		public void RemoveReminder(ReminderInfo reminder)
		{
			Dispatcher.Invoke(DispatcherPriority.Normal, new Action(() => _viewModel.Reminders.Remove(reminder)));
		}

		private readonly HashSet<ReminderInfo> _handledReminders = new HashSet<ReminderInfo>();

		private void SnoozeComboBox_DropDownOpened(object sender, EventArgs e)
		{
			RefreshSnoozeOptions((ComboBox)sender);
		}

		private void SnoozeOption_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
		{
			var item = sender as ComboBoxItem;
			if (item == null || !(item.Content is int))
				return;

			var combo = ItemsControl.ItemsControlFromItemContainer(item) as ComboBox;
			if (combo == null)
				return;

			e.Handled = true;
			SnoozeFromElement(combo, (int)item.Content);
		}

		private void SnoozeComboBox_PreviewKeyDown(object sender, KeyEventArgs e)
		{
			if (e.Key != Key.Enter)
				return;

			var combo = (ComboBox)sender;
			int minutes;
			if (TryParseSnoozeMinutes(combo.Text, out minutes))
			{
				e.Handled = true;
				SnoozeFromElement(combo, minutes);
				return;
			}

			if (!combo.IsDropDownOpen)
				return;

			var highlighted = GetHighlightedItem(combo);
			if (highlighted == null || !(highlighted.Content is int))
				return;

			e.Handled = true;
			SnoozeFromElement(combo, (int)highlighted.Content);
		}

		private static ComboBoxItem GetHighlightedItem(ComboBox combo)
		{
			for (var i = 0; i < combo.Items.Count; i++)
			{
				var item = combo.ItemContainerGenerator.ContainerFromIndex(i) as ComboBoxItem;
				if (item != null && item.IsHighlighted)
					return item;
			}
			return null;
		}

		private static void RefreshSnoozeOptions(ComboBox combo)
		{
			var reminder = combo.DataContext as ReminderInfo;
			var text = combo.Text;
			var available = reminder == null
				? new List<int>()
				: reminder.GetAvailableSnoozeMinutes(DateTime.Now);

			combo.Items.Clear();
			foreach (var minutes in available)
				combo.Items.Add(minutes);
			combo.SelectedIndex = -1;
			combo.Text = text;
		}

		private static bool TryParseSnoozeMinutes(string text, out int minutes)
		{
			if (!int.TryParse(text, out minutes))
				return false;
			return minutes >= 0;
		}

		private void SnoozeFromElement(FrameworkElement element, int minutes)
		{
			var reminder = GetReminder(element);
			if (!_handledReminders.Add(reminder))
				return;

			_reminderDispatcher.SnoozeReminder(reminder, minutes);
		}

		private void DismissClick(object sender, RoutedEventArgs e)
		{
			_reminderDispatcher.DismissReminder(GetReminder((FrameworkElement)sender));
		}

		private void DismissAndOpenClick(object sender, RoutedEventArgs e)
		{
			_reminderDispatcher.DismissAndOpenReminder(GetReminder((FrameworkElement)sender));
		}

		private static ReminderInfo GetReminder(FrameworkElement element)
		{
			var reminder = element.DataContext as ReminderInfo;
			if (reminder == null)
				throw new Exception("Bad data context");
			return reminder;
		}
	}

	internal delegate void ClossAllHandler(object sender, EventArgs args);
}