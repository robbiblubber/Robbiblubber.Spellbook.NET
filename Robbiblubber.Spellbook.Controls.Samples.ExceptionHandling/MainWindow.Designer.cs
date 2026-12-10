namespace Robbiblubber.Spellbook.Controls.Samples.ExceptionHandling;

partial class MainWindow
{
	/// <summary>
	/// Required designer variable.
	/// </summary>
	private System.ComponentModel.IContainer components = null;

	/// <summary>
	/// Clean up any resources being used.
	/// </summary>
	/// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
	protected override void Dispose(bool disposing)
	{
		if(disposing && (components != null))
		{
			components.Dispose();
		}
		base.Dispose(disposing);
	}

	#region Windows Form Designer generated code

	/// <summary>
	/// Required method for Designer support - do not modify
	/// the contents of this method with the code editor.
	/// </summary>
	private void InitializeComponent()
	{
		_ButtonUi = new Button();
		_ButtonAsync = new Button();
		_ButtonForget = new Button();
		_ButtonUnobserved = new Button();
		_ButtonRepeat = new Button();
		_ButtonWrite = new Button();
		_ButtonHandle = new Button();
		_ButtonThread = new Button();
		_ButtonOpenLog = new Button();
		_CheckReport = new CheckBox();
		_CheckSuppress = new CheckBox();
		_CheckGerman = new CheckBox();
		_GroupActions = new GroupBox();
		_GroupOptions = new GroupBox();
		_ListLog = new ListBox();
		_GroupActions.SuspendLayout();
		_GroupOptions.SuspendLayout();
		SuspendLayout();
		//
		// _ButtonUi
		//
		_ButtonUi.Location = new Point(12, 24);
		_ButtonUi.Name = "_ButtonUi";
		_ButtonUi.Size = new Size(260, 27);
		_ButtonUi.TabIndex = 0;
		_ButtonUi.Text = "Exception in &event handler";
		_ButtonUi.UseVisualStyleBackColor = true;
		_ButtonUi.Click += _ButtonUi_Click;
		//
		// _ButtonAsync
		//
		_ButtonAsync.Location = new Point(12, 57);
		_ButtonAsync.Name = "_ButtonAsync";
		_ButtonAsync.Size = new Size(260, 27);
		_ButtonAsync.TabIndex = 1;
		_ButtonAsync.Text = "Exception in &async void handler";
		_ButtonAsync.UseVisualStyleBackColor = true;
		_ButtonAsync.Click += _ButtonAsync_Click;
		//
		// _ButtonForget
		//
		_ButtonForget.Location = new Point(12, 90);
		_ButtonForget.Name = "_ButtonForget";
		_ButtonForget.Size = new Size(260, 27);
		_ButtonForget.TabIndex = 2;
		_ButtonForget.Text = "Error in &forgotten task (Forget)";
		_ButtonForget.UseVisualStyleBackColor = true;
		_ButtonForget.Click += _ButtonForget_Click;
		//
		// _ButtonUnobserved
		//
		_ButtonUnobserved.Location = new Point(12, 123);
		_ButtonUnobserved.Name = "_ButtonUnobserved";
		_ButtonUnobserved.Size = new Size(260, 27);
		_ButtonUnobserved.TabIndex = 3;
		_ButtonUnobserved.Text = "&Unobserved task";
		_ButtonUnobserved.UseVisualStyleBackColor = true;
		_ButtonUnobserved.Click += _ButtonUnobserved_Click;
		//
		// _ButtonRepeat
		//
		_ButtonRepeat.Location = new Point(12, 156);
		_ButtonRepeat.Name = "_ButtonRepeat";
		_ButtonRepeat.Size = new Size(260, 27);
		_ButtonRepeat.TabIndex = 4;
		_ButtonRepeat.Text = "&Same exception 3 times";
		_ButtonRepeat.UseVisualStyleBackColor = true;
		_ButtonRepeat.Click += _ButtonRepeat_Click;
		//
		// _ButtonWrite
		//
		_ButtonWrite.Location = new Point(12, 189);
		_ButtonWrite.Name = "_ButtonWrite";
		_ButtonWrite.Size = new Size(260, 27);
		_ButtonWrite.TabIndex = 5;
		_ButtonWrite.Text = "&Write handled error to log";
		_ButtonWrite.UseVisualStyleBackColor = true;
		_ButtonWrite.Click += _ButtonWrite_Click;
		//
		// _ButtonHandle
		//
		_ButtonHandle.Location = new Point(12, 222);
		_ButtonHandle.Name = "_ButtonHandle";
		_ButtonHandle.Size = new Size(260, 27);
		_ButtonHandle.TabIndex = 6;
		_ButtonHandle.Text = "&Handle error, cannot continue";
		_ButtonHandle.UseVisualStyleBackColor = true;
		_ButtonHandle.Click += _ButtonHandle_Click;
		//
		// _ButtonThread
		//
		_ButtonThread.Location = new Point(12, 255);
		_ButtonThread.Name = "_ButtonThread";
		_ButtonThread.Size = new Size(260, 27);
		_ButtonThread.TabIndex = 7;
		_ButtonThread.Text = "Exception on other &thread (ends app)";
		_ButtonThread.UseVisualStyleBackColor = true;
		_ButtonThread.Click += _ButtonThread_Click;
		//
		// _ButtonOpenLog
		//
		_ButtonOpenLog.Location = new Point(12, 288);
		_ButtonOpenLog.Name = "_ButtonOpenLog";
		_ButtonOpenLog.Size = new Size(260, 27);
		_ButtonOpenLog.TabIndex = 8;
		_ButtonOpenLog.Text = "&Open log folder";
		_ButtonOpenLog.UseVisualStyleBackColor = true;
		_ButtonOpenLog.Click += _ButtonOpenLog_Click;
		//
		// _CheckReport
		//
		_CheckReport.AutoSize = true;
		_CheckReport.Checked = true;
		_CheckReport.CheckState = CheckState.Checked;
		_CheckReport.Location = new Point(12, 24);
		_CheckReport.Name = "_CheckReport";
		_CheckReport.Size = new Size(250, 19);
		_CheckReport.TabIndex = 0;
		_CheckReport.Text = "&Report handler (ReportRequested)";
		_CheckReport.UseVisualStyleBackColor = true;
		_CheckReport.CheckedChanged += _CheckReport_CheckedChanged;
		//
		// _CheckSuppress
		//
		_CheckSuppress.AutoSize = true;
		_CheckSuppress.Location = new Point(12, 50);
		_CheckSuppress.Name = "_CheckSuppress";
		_CheckSuppress.Size = new Size(250, 19);
		_CheckSuppress.TabIndex = 1;
		_CheckSuppress.Text = "Su&ppress dialog (ExceptionOccurred)";
		_CheckSuppress.UseVisualStyleBackColor = true;
		_CheckSuppress.CheckedChanged += _CheckSuppress_CheckedChanged;
		//
		// _CheckGerman
		//
		_CheckGerman.AutoSize = true;
		_CheckGerman.Location = new Point(12, 76);
		_CheckGerman.Name = "_CheckGerman";
		_CheckGerman.Size = new Size(250, 19);
		_CheckGerman.TabIndex = 2;
		_CheckGerman.Text = "&German texts (ExceptionHandlerTexts)";
		_CheckGerman.UseVisualStyleBackColor = true;
		_CheckGerman.CheckedChanged += _CheckGerman_CheckedChanged;
		//
		// _GroupActions
		//
		_GroupActions.Controls.AddRange(new Control[] { _ButtonUi, _ButtonAsync, _ButtonForget, _ButtonUnobserved, _ButtonRepeat, _ButtonWrite, _ButtonHandle, _ButtonThread, _ButtonOpenLog });
		_GroupActions.Location = new Point(12, 12);
		_GroupActions.Name = "_GroupActions";
		_GroupActions.Size = new Size(284, 327);
		_GroupActions.TabIndex = 0;
		_GroupActions.TabStop = false;
		_GroupActions.Text = "Actions";
		//
		// _GroupOptions
		//
		_GroupOptions.Controls.AddRange(new Control[] { _CheckReport, _CheckSuppress, _CheckGerman });
		_GroupOptions.Location = new Point(308, 12);
		_GroupOptions.Name = "_GroupOptions";
		_GroupOptions.Size = new Size(460, 110);
		_GroupOptions.TabIndex = 1;
		_GroupOptions.TabStop = false;
		_GroupOptions.Text = "Options";
		//
		// _ListLog
		//
		_ListLog.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
		_ListLog.FormattingEnabled = true;
		_ListLog.HorizontalScrollbar = true;
		_ListLog.IntegralHeight = false;
		_ListLog.Location = new Point(308, 130);
		_ListLog.Name = "_ListLog";
		_ListLog.Size = new Size(460, 209);
		_ListLog.TabIndex = 2;
		//
		// MainWindow
		//
		AutoScaleDimensions = new SizeF(7F, 15F);
		AutoScaleMode = AutoScaleMode.Font;
		ClientSize = new Size(780, 351);
		Controls.Add(_ListLog);
		Controls.Add(_GroupOptions);
		Controls.Add(_GroupActions);
		Name = "MainWindow";
		StartPosition = FormStartPosition.CenterScreen;
		Text = "Spellbook Exception Handling Sample";
		_GroupActions.ResumeLayout(false);
		_GroupOptions.ResumeLayout(false);
		_GroupOptions.PerformLayout();
		ResumeLayout(false);
	}

	#endregion

	private Button _ButtonUi;
	private Button _ButtonAsync;
	private Button _ButtonForget;
	private Button _ButtonUnobserved;
	private Button _ButtonRepeat;
	private Button _ButtonWrite;
	private Button _ButtonHandle;
	private Button _ButtonThread;
	private Button _ButtonOpenLog;
	private CheckBox _CheckReport;
	private CheckBox _CheckSuppress;
	private CheckBox _CheckGerman;
	private GroupBox _GroupActions;
	private GroupBox _GroupOptions;
	private ListBox _ListLog;
}
