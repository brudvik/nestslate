/** The longest side a photo is sent with. Large enough for a TV, small enough to stay well under the 2 MB limit. */
export const PHOTO_MAX_SIDE = 1920;

/**
 * Scales a picture down and re-encodes it as JPEG in the browser before upload. Drawing it on a canvas turns it the
 * right way up and leaves out EXIF data, such as where and with what a photo was taken.
 * @param file The picture the member chose.
 * @returns The JPEG to upload.
 * @throws When the browser cannot read the picture (for example HEIC outside Safari).
 */
export async function toUploadJpeg(file: Blob): Promise<Blob> {
  const bitmap = await createImageBitmap(file, { imageOrientation: 'from-image' });
  const scale = Math.min(1, PHOTO_MAX_SIDE / Math.max(bitmap.width, bitmap.height));
  const canvas = document.createElement('canvas');
  canvas.width = Math.max(1, Math.round(bitmap.width * scale));
  canvas.height = Math.max(1, Math.round(bitmap.height * scale));
  canvas.getContext('2d')!.drawImage(bitmap, 0, 0, canvas.width, canvas.height);
  bitmap.close();
  const blob = await new Promise<Blob | null>((resolve) => canvas.toBlob(resolve, 'image/jpeg', 0.85));
  if (!blob) throw new Error('photo.unreadable');
  return blob;
}
