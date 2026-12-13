using System;

namespace TamilNaduBusSimulator.CloudSave
{
    public sealed class CloudSaveException : Exception
    {
        public long StatusCode { get; private set; }
        public string ErrorCode { get; private set; }
        public string RequestId { get; private set; }
        public bool IsRevisionConflict
        {
            get { return StatusCode == 409 || ErrorCode == "REVISION_CONFLICT"; }
        }

        public CloudSaveException(string message)
            : base(message)
        {
        }

        public CloudSaveException(
            string message, long statusCode, string errorCode, string requestId)
            : base(message)
        {
            StatusCode = statusCode;
            ErrorCode = errorCode;
            RequestId = requestId;
        }
    }
}
