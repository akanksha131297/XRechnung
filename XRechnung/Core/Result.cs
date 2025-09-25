namespace XRechnung.Core
{
    public class Result<T>
    {
        public bool IsSuccess { get; private set; }
        public T Value { get; private set; }
        public string Error { get; private set; }
        
        private Result(T value)
        {
            IsSuccess = true;
            Value = value;
            Error = string.Empty;
        }
        
        private Result(string error)
        {
            IsSuccess = false;
            Error = error;
            Value = default!;
        }
        
        public static Result<T> Success(T value) => new(value);
        public static Result<T> Failure(string error) => new(error);
        
        public static implicit operator Result<T>(T value) => Success(value);
        public static implicit operator Result<T>(string error) => Failure(error);
    }    
}
