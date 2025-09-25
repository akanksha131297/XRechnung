using System.Collections.ObjectModel;
using System.Windows;
using Microsoft.Win32;
using XRechnung.Core.Interfaces;
using XRechnung.Core.ViewModels;
using XRechnung.Model;

namespace XRechnung.ViewModels
{
    public class MainWindowViewModel : BaseViewModel
    {
        private readonly IValidationService _validationService;

        // Fields
        private string _selectedFilePath = string.Empty;
        private string _statusMessage = "Ready";
        private bool _isValidating = false;
        private ObservableCollection<ValidationMessage> _validationMessages = new();

        // Properties
        public string SelectedFilePath
        {
            get => _selectedFilePath;
            set => SetField(ref _selectedFilePath, value);
        }

        public string StatusMessage
        {
            get => _statusMessage;
            set => SetField(ref _statusMessage, value);
        }

        public bool IsValidating
        {
            get => _isValidating;
            set => SetField(ref _isValidating, value);
        }

        public ObservableCollection<ValidationMessage> ValidationMessages
        {
            get => _validationMessages;
            set => SetField(ref _validationMessages, value);
        }

        public bool HasSelectedFile => !string.IsNullOrEmpty(SelectedFilePath);
        public bool CanValidate => HasSelectedFile && !IsValidating;
        public MainWindowViewModel(IValidationService validationService)
        {
            _validationService = validationService ?? throw new ArgumentNullException(nameof(validationService));
        }

        public async Task SelectFileAsync()
        {
            var dialog = new OpenFileDialog
            {
                Filter = "XML Files (*.xml)|*.xml|All Files (*.*)|*.*",
                Title = "Select XRechnung XML File"
            };

            if (dialog.ShowDialog() == true)
            {
                SelectedFilePath = dialog.FileName;
                await ValidateAsync().ConfigureAwait(false);
            }
        }
        public async Task ValidateAsync()
        {
            if (string.IsNullOrWhiteSpace(SelectedFilePath))
                return;

            try
            {
                IsValidating = true;
                StatusMessage = "Validating...";
                ClearValidationMessages();

                var result = await _validationService.ValidateAsync(SelectedFilePath).ConfigureAwait(false);

                await Application.Current.Dispatcher.InvokeAsync(() =>
                {
                    if (result.IsSuccess)
                    {
                        var validationResult = result.Value;
                        foreach (var message in validationResult.Messages)
                        {
                            ValidationMessages.Add(message);
                        }

                        var summary = validationResult.IsValid 
                            ? "✅ Validation completed successfully" 
                            : $"❌ Validation failed with {validationResult.ErrorCount} error(s)";
                        
                        StatusMessage = $"{summary} - {validationResult.ValidationTime.TotalMilliseconds:F0}ms";
                    }
                    else
                    {
                        ValidationMessages.Add(new ValidationMessage
                        {
                            Severity = ValidationSeverity.Error,
                            Message = result.Error
                        });
                        StatusMessage = "Validation failed";
                    }
                });
            }
            catch (Exception ex)
            {
                await Application.Current.Dispatcher.InvokeAsync(() =>
                {
                    ValidationMessages.Add(new ValidationMessage
                    {
                        Severity = ValidationSeverity.Error,
                        Message = $"Unexpected error: {ex.Message}"
                    });
                    StatusMessage = "Validation failed";
                });
            }
            finally
            {
                IsValidating = false;
            }
        }
        
        public void Clear()
        {
            ClearValidationMessages();
            SelectedFilePath = string.Empty;
            StatusMessage = "Ready";
        }

        private void ClearValidationMessages() => ValidationMessages.Clear();

        protected override void OnPropertyChanged(string? propertyName = null)
        {
            base.OnPropertyChanged(propertyName);
            
            if (propertyName == nameof(SelectedFilePath))
            {
                OnPropertyChanged(nameof(HasSelectedFile));
                OnPropertyChanged(nameof(CanValidate));
            }
            else if (propertyName == nameof(IsValidating))
            {
                OnPropertyChanged(nameof(CanValidate));
            }
        }
    }
}
