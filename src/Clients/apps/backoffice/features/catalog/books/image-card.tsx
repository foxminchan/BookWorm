"use client";

import { useCallback, useState } from "react";

import Image from "next/image";

import imageCompression from "browser-image-compression";
import { Loader2, Upload } from "lucide-react";
import { type FileRejection, useDropzone } from "react-dropzone";

import { Button } from "@workspace/ui/components/button";
import {
  Card,
  CardContent,
  CardDescription,
  CardHeader,
  CardTitle,
} from "@workspace/ui/components/card";
import { toast } from "@workspace/ui/components/sonner";
import { cn } from "@workspace/ui/lib/utils";

const MAX_IMAGE_BYTES = 5 * 1024 * 1024;
const REJECTION_MESSAGES: Record<string, string> = {
  "file-too-large": "Image size must be 5 MB or smaller",
  "file-invalid-type": "Please select a valid image file",
};
const COMPRESSION_OPTIONS = {
  maxSizeMB: 1,
  maxWidthOrHeight: 1600,
  useWebWorker: true,
};

type ImageCardProps = Readonly<{
  bookId?: string;
  bookName?: string;
  imagePreview: string | null;
  onImageSelect: (file: File) => void;
  onImageRemove: () => void;
  onImageError: () => void;
}>;

export function ImageCard({
  bookId,
  bookName,
  imagePreview,
  onImageSelect,
  onImageRemove,
  onImageError,
}: ImageCardProps) {
  const [isCompressing, setIsCompressing] = useState(false);

  const handleDropAccepted = useCallback(
    async (acceptedFiles: File[]) => {
      await Promise.all(
        acceptedFiles.slice(0, 1).map(async (file) => {
          setIsCompressing(true);
          try {
            const compressed = await imageCompression(
              file,
              COMPRESSION_OPTIONS,
            );
            const normalizedFile =
              compressed instanceof File
                ? compressed
                : new File([compressed], file.name, {
                    type: file.type || "image/jpeg",
                  });
            onImageSelect(normalizedFile);
          } catch (error: unknown) {
            console.warn(
              "Image compression failed; using original file:",
              error,
            );
            onImageSelect(file);
          } finally {
            setIsCompressing(false);
          }
        }),
      );
    },
    [onImageSelect],
  );

  const handleDropRejected = useCallback((rejections: FileRejection[]) => {
    for (const rejection of rejections.slice(0, 1)) {
      for (const error of rejection.errors.slice(0, 1)) {
        toast.error(REJECTION_MESSAGES[error.code] ?? error.message);
      }
    }
  }, []);

  const { getRootProps, getInputProps, isDragActive, open } = useDropzone({
    accept: { "image/*": [] },
    maxFiles: 1,
    maxSize: MAX_IMAGE_BYTES,
    disabled: isCompressing,
    noClick: Boolean(imagePreview),
    onDropAccepted: (files) => {
      void handleDropAccepted(files);
    },
    onDropRejected: handleDropRejected,
  });

  const inputAriaLabel = imagePreview
    ? "Change book cover image"
    : "Upload book cover image";

  return (
    <Card>
      <CardHeader>
        <CardTitle>Image</CardTitle>
        <CardDescription>Upload a book cover image (optional)</CardDescription>
      </CardHeader>
      <CardContent className="space-y-4">
        <div
          {...getRootProps()}
          className={cn(
            "rounded-lg border-2 border-dashed border-border p-8 transition-colors",
            isDragActive && "border-primary bg-primary/5",
            !imagePreview && "cursor-pointer hover:border-primary/60",
          )}
        >
          <input {...getInputProps()} aria-label={inputAriaLabel} />

          {imagePreview ? (
            <div className="flex flex-col items-center gap-4">
              <Image
                src={imagePreview}
                alt={
                  bookName
                    ? `Cover image for ${bookName}`
                    : "Book cover preview"
                }
                width={96}
                height={128}
                onError={onImageError}
                className="rounded object-cover"
              />
              <div className="flex w-full flex-col gap-2 sm:flex-row sm:justify-center">
                <Button
                  type="button"
                  variant="outline"
                  size="sm"
                  onClick={open}
                  disabled={isCompressing}
                >
                  {isCompressing ? (
                    <>
                      <Loader2 className="mr-2 h-4 w-4 animate-spin" />
                      Optimizing...
                    </>
                  ) : (
                    "Change Image"
                  )}
                </Button>
                {bookId && (
                  <Button
                    type="button"
                    variant="destructive"
                    size="sm"
                    onClick={onImageRemove}
                    disabled={isCompressing}
                    aria-label="Remove current book cover image"
                  >
                    Remove Image
                  </Button>
                )}
              </div>
            </div>
          ) : (
            <div className="flex flex-col items-center justify-center gap-2 text-center">
              {isCompressing ? (
                <>
                  <Loader2 className="h-8 w-8 animate-spin text-muted-foreground" />
                  <p className="text-sm text-muted-foreground">
                    Optimizing image...
                  </p>
                </>
              ) : (
                <>
                  <Upload
                    className="h-8 w-8 text-muted-foreground"
                    aria-hidden="true"
                  />
                  <p className="text-sm font-medium">
                    {isDragActive
                      ? "Drop the cover image here"
                      : "Drag & drop a cover image, or click to select"}
                  </p>
                  <p className="text-xs text-muted-foreground">
                    PNG, JPG, or WebP up to 5 MB (auto-optimized)
                  </p>
                </>
              )}
            </div>
          )}
        </div>
      </CardContent>
    </Card>
  );
}
