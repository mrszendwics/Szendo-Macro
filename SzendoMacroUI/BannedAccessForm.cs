using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace SzendoMacroUI;

internal sealed class BannedAccessForm : Form
{
	private const string DefaultAppealUrl = "https://discord.gg/R2vZdDBmS4";

	public BannedAccessForm(string message)
	{
		Text = "Szendo Macro — Access denied";
		StartPosition = FormStartPosition.CenterScreen;
		FormBorderStyle = FormBorderStyle.FixedSingle;
		MaximizeBox = false;
		MinimizeBox = false;
		ShowInTaskbar = true;
		ClientSize = new Size(560, 360);
		BackColor = Color.FromArgb(5, 12, 9);
		ForeColor = Color.FromArgb(239, 247, 243);
		Font = new Font("Segoe UI", 10F, FontStyle.Regular, GraphicsUnit.Point);

		Panel header = new Panel
		{
			Dock = DockStyle.Top,
			Height = 72,
			BackColor = Color.FromArgb(9, 22, 16)
		};
		header.Paint += (_, e) =>
		{
			using Pen pen = new Pen(Color.FromArgb(43, 210, 91), 1F);
			e.Graphics.DrawLine(pen, 18, header.Height - 1, header.Width - 18, header.Height - 1);
		};
		Controls.Add(header);

		Label brand = new Label
		{
			Text = "SZENDO",
			AutoSize = true,
			Location = new Point(24, 16),
			ForeColor = Color.FromArgb(245, 255, 249),
			Font = new Font("Segoe UI", 18F, FontStyle.Bold)
		};
		header.Controls.Add(brand);
		Label product = new Label
		{
			Text = "MACRO ACCESS CONTROL",
			AutoSize = true,
			Location = new Point(27, 45),
			ForeColor = Color.FromArgb(65, 220, 110),
			Font = new Font("Segoe UI", 8.5F, FontStyle.Bold)
		};
		header.Controls.Add(product);

		Panel icon = new Panel
		{
			Location = new Point(38, 112),
			Size = new Size(76, 76),
			BackColor = Color.FromArgb(92, 24, 29)
		};
		icon.Paint += (_, e) =>
		{
			e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
			using Brush brush = new SolidBrush(Color.FromArgb(238, 76, 82));
			e.Graphics.FillEllipse(brush, 2, 2, 72, 72);
			using Pen pen = new Pen(Color.FromArgb(255, 218, 218), 7F);
			e.Graphics.DrawLine(pen, 23, 23, 53, 53);
			e.Graphics.DrawLine(pen, 53, 23, 23, 53);
		};
		Controls.Add(icon);

		Label title = new Label
		{
			Text = "MACRO ACCESS BLOCKED",
			AutoSize = true,
			Location = new Point(140, 111),
			ForeColor = Color.FromArgb(255, 105, 105),
			Font = new Font("Segoe UI", 15F, FontStyle.Bold)
		};
		Controls.Add(title);
		Label detail = new Label
		{
			Text = "You have been banned from Szendo Macro.",
			AutoSize = false,
			Size = new Size(370, 50),
			Location = new Point(140, 149),
			ForeColor = Color.FromArgb(225, 235, 230),
			Font = new Font("Segoe UI", 10.5F, FontStyle.Regular)
		};
		Controls.Add(detail);

		Label appeal = new Label
		{
			Text = "You can appeal this decision in the Szendo Tweaks Discord server.",
			AutoSize = false,
			Size = new Size(480, 36),
			Location = new Point(40, 214),
			ForeColor = Color.FromArgb(155, 176, 164)
		};
		Controls.Add(appeal);

		LinkLabel link = new LinkLabel
		{
			Text = DefaultAppealUrl,
			AutoSize = true,
			Location = new Point(40, 249),
			LinkColor = Color.FromArgb(77, 220, 115),
			ActiveLinkColor = Color.White,
			VisitedLinkColor = Color.FromArgb(77, 220, 115)
		};
		link.LinkClicked += (_, _) =>
		{
			try
			{
				Process.Start(new ProcessStartInfo(DefaultAppealUrl) { UseShellExecute = true });
			}
			catch
			{
				MessageBox.Show(this, "The invite link could not be opened. Join the Szendo Tweaks Discord server manually.", "Could not open link", MessageBoxButtons.OK, MessageBoxIcon.Information);
			}
		};
		Controls.Add(link);

		Button close = new Button
		{
			Text = "EXIT",
			DialogResult = DialogResult.OK,
			Location = new Point(408, 295),
			Size = new Size(110, 36),
			FlatStyle = FlatStyle.Flat,
			BackColor = Color.FromArgb(35, 155, 70),
			ForeColor = Color.White,
			Font = new Font("Segoe UI", 9F, FontStyle.Bold)
		};
		close.FlatAppearance.BorderColor = Color.FromArgb(65, 220, 110);
		AcceptButton = close;
		Controls.Add(close);
	}
}
