export interface FileValidationOptions {
  maxBytes: number;
  allowedTypes: readonly string[];
  label: string;
}

/** Client-side upload guard. The server remains authoritative for media validation. */
export function validateUploadFile(file: File, options: FileValidationOptions): string | null {
  if (file.size <= 0 || file.size > options.maxBytes) {
    const limit = options.maxBytes >= 1024 * 1024
      ? `${Math.floor(options.maxBytes / (1024 * 1024))} MiB`
      : `${options.maxBytes} bytes`;
    return `${options.label} must be between 1 byte and ${limit}.`;
  }
  if (!options.allowedTypes.includes(file.type)) {
    return `${options.label} has an unsupported media type.`;
  }
  return null;
}
