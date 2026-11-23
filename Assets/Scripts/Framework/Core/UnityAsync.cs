using System;
using System.Threading.Tasks;
using UnityEngine;

namespace NightHotel.Framework
{
    internal static class UnityAsync
    {
        public static Task Wait(AsyncOperation operation)
        {
            if (operation == null) throw new InvalidOperationException("Unity 异步操作未创建。");
            if (operation.isDone) return Task.CompletedTask;
            var completion = new TaskCompletionSource<bool>();
            operation.completed += _ => completion.TrySetResult(true);
            return completion.Task;
        }
    }
}
