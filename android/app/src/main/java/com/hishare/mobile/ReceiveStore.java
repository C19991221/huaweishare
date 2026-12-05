package com.hishare.mobile;

import android.content.ContentResolver;
import android.content.ContentValues;
import android.content.Context;
import android.net.Uri;
import android.os.Build;
import android.os.Environment;
import android.provider.MediaStore;

import java.io.File;
import java.io.FileInputStream;
import java.io.OutputStream;

/**
 * 接收目录与「导出到公共下载目录」。
 *
 * <p>Android 10 起分区存储，应用不能按路径写公共 Download 目录，
 * 所以 Rust 一律落在应用专属的外部目录（无需任何权限、任何机型都能写），
 * 收完之后再由 Java 用 MediaStore 复制一份到公共「下载」，用户才找得到。
 */
final class ReceiveStore {
    static final String SUB_DIR = "Huawei Share";
    /** 对外暴露给别的应用时用同一个目录名（见 SharedFileProvider）。 */
    static final String PUBLIC_SUB_DIR = SUB_DIR;

    /** 超过这个大小就不复制了——复制一份 1 GB 视频太亏，直接告诉用户路径。 */
    private static final long COPY_LIMIT = 256L * 1024 * 1024;

    private ReceiveStore() {}

    static File ensureDir(Context context) {
        File dir = pick(context);
        //noinspection ResultOfMethodCallIgnored
        dir.mkdirs();
        return dir;
    }

    static File pick(Context context) {
        File base = null;
        try {
            base = context.getExternalFilesDir(Environment.DIRECTORY_DOWNLOADS);
        } catch (Exception ignored) {
        }
        if (base == null) {
            try {
                base = context.getExternalFilesDir(null);
            } catch (Exception ignored) {
            }
        }
        if (base == null) {
            base = new File(context.getFilesDir(), "received");
        }
        return new File(base, SUB_DIR);
    }

    /**
     * 公共「下载/Huawei Share」的等价路径。
     *
     * <p>分区存储下应用不能按路径写这里，只有通过 MediaStore 插入才成功；
     * 这个方法只用来拼扫描路径与界面提示文案。
     */
    static File publicDir() {
        return new File(
                Environment.getExternalStoragePublicDirectory(Environment.DIRECTORY_DOWNLOADS),
                SUB_DIR);
    }

    /**
     * 把收到的文件导入公共「下载」目录。
     *
     * @return true 表示已导入（可以删掉应用目录里的副本）
     */
    static boolean publish(Context context, File src) {
        if (Build.VERSION.SDK_INT < 29) {
            // 老系统有 WRITE_EXTERNAL_STORAGE 就能直接写公共目录，
            // 但为了少一条权限，这里仍然走「留在应用目录 + 提示路径」。
            return false;
        }
        if (src == null || !src.isFile()) {
            return false;
        }
        if (src.length() > COPY_LIMIT) {
            return false;
        }
        ContentResolver resolver = context.getContentResolver();
        ContentValues values = new ContentValues();
        values.put(MediaStore.Downloads.DISPLAY_NAME, src.getName());
        values.put(MediaStore.Downloads.MIME_TYPE, mimeOf(src.getName()));
        values.put(MediaStore.Downloads.RELATIVE_PATH,
                Environment.DIRECTORY_DOWNLOADS + "/" + SUB_DIR);
        values.put(MediaStore.Downloads.IS_PENDING, 1);

        Uri target = null;
        try {
            target = resolver.insert(MediaStore.Downloads.EXTERNAL_CONTENT_URI, values);
            if (target == null) {
                return false;
            }
            try (FileInputStream in = new FileInputStream(src);
                 OutputStream out = resolver.openOutputStream(target)) {
                if (out == null) {
                    return false;
                }
                byte[] buf = new byte[128 * 1024];
                int n;
                while ((n = in.read(buf)) > 0) {
                    out.write(buf, 0, n);
                }
                out.flush();
            }
            ContentValues done = new ContentValues();
            done.put(MediaStore.Downloads.IS_PENDING, 0);
            resolver.update(target, done, null, null);
            return true;
        } catch (Exception e) {
            if (target != null) {
                try {
                    resolver.delete(target, null, null);
                } catch (Exception ignored) {
                }
            }
            return false;
        }
    }

    static String mimeOf(String name) {
        String lower = name.toLowerCase(java.util.Locale.US);
        if (lower.endsWith(".jpg") || lower.endsWith(".jpeg")) return "image/jpeg";
        if (lower.endsWith(".png")) return "image/png";
        if (lower.endsWith(".heic")) return "image/heic";
        if (lower.endsWith(".gif")) return "image/gif";
        if (lower.endsWith(".webp")) return "image/webp";
        if (lower.endsWith(".mp4")) return "video/mp4";
        if (lower.endsWith(".mov")) return "video/quicktime";
        if (lower.endsWith(".mp3")) return "audio/mpeg";
        if (lower.endsWith(".pdf")) return "application/pdf";
        if (lower.endsWith(".apk")) return "application/vnd.android.package-archive";
        if (lower.endsWith(".txt")) return "text/plain";
        if (lower.endsWith(".zip")) return "application/zip";
        return "application/octet-stream";
    }
}
