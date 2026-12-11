using System;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using SuperReminder.Models;

namespace UnitTests
{
	[TestClass]
	public class ReminderInfoSnoozeOptionsTest
	{
		[TestMethod]
		public void GetAvailableSnoozeMinutes_OmitsOptionsThatAreNotLessThanTimeLeft()
		{
			var now = new DateTime(2026, 10, 1, 9, 0, 0);
			var reminder = new ReminderInfo { StartTime = now.AddMinutes(6) };

			var options = reminder.GetAvailableSnoozeMinutes(now).ToArray();

			CollectionAssert.AreEqual(new[] { 0, 1, 3, 5 }, options);
		}

		[TestMethod]
		public void GetAvailableSnoozeMinutes_ExcludesOptionEqualToTimeLeft()
		{
			var now = new DateTime(2026, 10, 1, 9, 0, 0);
			var reminder = new ReminderInfo { StartTime = now.AddMinutes(5) };

			var options = reminder.GetAvailableSnoozeMinutes(now).ToArray();

			CollectionAssert.AreEqual(new[] { 0, 1, 3 }, options);
		}

		[TestMethod]
		public void GetAvailableSnoozeMinutes_ReturnsEmptyWhenMeetingHasStarted()
		{
			var now = new DateTime(2026, 10, 1, 9, 0, 0);
			var reminder = new ReminderInfo { StartTime = now.AddMinutes(-1) };

			var options = reminder.GetAvailableSnoozeMinutes(now).ToArray();

			Assert.AreEqual(0, options.Length);
		}
	}
}
