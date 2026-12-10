namespace Robbiblubber.Spellbook;



/// <summary>This class provides helpers for tasks.</summary>
public static class TaskOp
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private static methods                                                                                           //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Reports the error of a completed task.</summary>
	/// <param name="task">Task.</param>
	/// <param name="context">Context of the error.</param>
	/// <remarks>Cancelled tasks and tasks that end with an <see cref="OperationCanceledException"/> are not errors.</remarks>
	private static void _Observe(Task task, string? context)
	{
		if(!task.IsFaulted) return;

		AggregateException error = task.Exception!;
		Exception rval = ((error.InnerExceptions.Count == 1) ? error.InnerExceptions[0] : error);
		if(rval is OperationCanceledException) return;

		ErrorLog.Report(rval, context);
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public static methods                                                                                            //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Lets a task run without waiting for it; an error of the task is reported with <see cref="ErrorLog.Report"/>.</summary>
	/// <param name="task">Task.</param>
	/// <param name="context">Short description of the task for the log, NULL if none.</param>
	/// <remarks>Use this method instead of discarding the task (<c>_ = DoAsync();</c>), where the error would be lost. Cancellation is
	///          not an error. The error is reported on the thread that completes the task.</remarks>
	public static void Forget(this Task task, string? context = null)
	{
		ArgumentNullException.ThrowIfNull(task);

		if(task.IsCompleted)
		{
			_Observe(task, context);
			return;
		}
		task.ContinueWith(m => _Observe(m, context), CancellationToken.None, TaskContinuationOptions.ExecuteSynchronously, TaskScheduler.Default);
	}


	/// <summary>Lets a task run without waiting for it; an error of the task is reported with <see cref="ErrorLog.Report"/>.</summary>
	/// <param name="task">Task.</param>
	/// <param name="context">Short description of the task for the log, NULL if none.</param>
	/// <remarks>See <see cref="Forget(Task, string?)"/>.</remarks>
	public static void Forget(this ValueTask task, string? context = null)
	{
		if(task.IsCompletedSuccessfully) return;
		task.AsTask().Forget(context);
	}


	/// <summary>Lets a task run without waiting for it; an error of the task is reported with <see cref="ErrorLog.Report"/>.</summary>
	/// <typeparam name="T">Result type.</typeparam>
	/// <param name="task">Task.</param>
	/// <param name="context">Short description of the task for the log, NULL if none.</param>
	/// <remarks>See <see cref="Forget(Task, string?)"/>.</remarks>
	public static void Forget<T>(this ValueTask<T> task, string? context = null)
	{
		if(task.IsCompletedSuccessfully) return;
		task.AsTask().Forget(context);
	}
}
