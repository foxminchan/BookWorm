import { useEffect, useRef, useState } from "react";

import { useRouter } from "next/navigation";

import { getInput, reset, useForm } from "@formisch/react";

import {
  formatETag,
  isPreconditionFailedError,
} from "@workspace/api-client/client";
import useAuthors from "@workspace/api-hooks/catalog/authors/useAuthors";
import useBook from "@workspace/api-hooks/catalog/books/useBook";
import useCreateBook from "@workspace/api-hooks/catalog/books/useCreateBook";
import useUpdateBook from "@workspace/api-hooks/catalog/books/useUpdateBook";
import useCategories from "@workspace/api-hooks/catalog/categories/useCategories";
import usePublishers from "@workspace/api-hooks/catalog/publishers/usePublishers";
import { toast } from "@workspace/ui/components/sonner";
import { DEFAULT_BOOK_IMAGE } from "@workspace/utils/constants";
import {
  type CreateBookInput,
  createBookSchema,
} from "@workspace/validations/catalog/books";

export function useBookForm(bookId?: string) {
  const router = useRouter();
  const [imagePreview, setImagePreview] = useState<string | null>(null);
  const [imageFile, setImageFile] = useState<File | undefined>(undefined);
  const [isRemoveImage, setIsRemoveImage] = useState(false);
  const [hasVersionConflict, setHasVersionConflict] = useState(false);
  const initializedBookIdRef = useRef<string | null>(null);

  const createMutation = useCreateBook();
  const updateMutation = useUpdateBook();
  const {
    data: bookData,
    isLoading: isLoadingBook,
    etag: bookEtag,
    refetch: refetchBook,
  } = useBook(bookId ?? "", {
    enabled: !!bookId,
  });

  const { data: authorsData, isLoading: isLoadingAuthors } = useAuthors();
  const { data: categoriesData, isLoading: isLoadingCategories } =
    useCategories();
  const { data: publishersData, isLoading: isLoadingPublishers } =
    usePublishers();

  const authors = authorsData ?? [];
  const categories = categoriesData ?? [];
  const publishers = publishersData ?? [];

  const form = useForm({
    schema: createBookSchema,
    initialInput: {
      name: "",
      description: "",
      price: undefined,
      priceSale: null,
      stockQuantity: 100,
      categoryId: "",
      publisherId: "",
      authorIds: [],
    },
  });

  useEffect(() => {
    if (bookData && bookId && initializedBookIdRef.current !== bookId) {
      initializedBookIdRef.current = bookId;
      reset(form, {
        initialInput: {
          name: bookData.name ?? "",
          description: bookData.description ?? "",
          price: bookData.price,
          priceSale: bookData.priceSale,
          stockQuantity: bookData.stockQuantity ?? 100,
          categoryId: bookData.category?.id ?? "",
          publisherId: bookData.publisher?.id ?? "",
          authorIds: bookData.authors.map((a) => a.id),
        },
      });
      if (bookData.imageUrl) {
        setImagePreview(bookData.imageUrl);
      }
      setHasVersionConflict(false);
    }
  }, [bookData, bookId, form]);

  const handleReloadLatest = () => {
    initializedBookIdRef.current = null;
    setHasVersionConflict(false);
    void refetchBook?.();
  };

  const onSubmit = (data: CreateBookInput) => {
    if (bookId) {
      const ifMatch = bookEtag ?? formatETag(bookData?.version);
      updateMutation.mutate(
        {
          request: {
            id: bookId,
            ...data,
            image: imageFile,
            isRemoveImage,
          },
          ...(ifMatch && { ifMatch }),
        },
        {
          onSuccess: () => {
            setHasVersionConflict(false);
            router.push("/books");
          },
          onError: (error) => {
            if (isPreconditionFailedError(error)) {
              setHasVersionConflict(true);
              toast.error(
                "This book was modified by another user. Reload the latest version to save your changes.",
              );
            } else {
              toast.error("Failed to update book");
            }
          },
        },
      );
    } else {
      createMutation.mutate(
        {
          ...data,
          image: imageFile,
        },
        {
          onSuccess: (response) => router.push(`/books?new=${response.id}`),
          onError: () => {
            toast.error("Failed to create book");
          },
        },
      );
    }
  };

  const handleImageSelect = (file: File) => {
    const reader = new FileReader();
    reader.onloadend = () => {
      if (typeof reader.result === "string") {
        setImagePreview(reader.result);
      }
    };
    reader.readAsDataURL(file);
    setImageFile(file);
    setIsRemoveImage(false);
  };

  const handleImageRemove = () => {
    setImagePreview(null);
    setImageFile(undefined);
    setIsRemoveImage(true);
  };

  const handleImageError = () => {
    setImagePreview(DEFAULT_BOOK_IMAGE);
  };

  const handleCancel = () => {
    router.back();
  };

  const currentInput = getInput(form);
  const isSubmitting = createMutation.isPending || updateMutation.isPending;
  const isLoadingClassificationData =
    isLoadingCategories || isLoadingPublishers || isLoadingAuthors;
  const isSubmitDisabled =
    isSubmitting ||
    (currentInput.authorIds?.length ?? 0) === 0 ||
    !currentInput.categoryId ||
    !currentInput.publisherId;

  return {
    form,
    bookData,
    authors,
    categories,
    publishers,
    imagePreview,
    hasVersionConflict,
    isLoadingBook,
    isLoadingClassificationData,
    isSubmitting,
    isSubmitDisabled,
    onSubmit,
    handleReloadLatest,
    handleImageSelect,
    handleImageRemove,
    handleImageError,
    handleCancel,
  };
}
