package com.hishare.mobile;

import android.content.ContentProvider;
import android.content.ContentValues;
import android.content.Context;
import android.database.Cursor;
import android.database.MatrixCursor;
import android.net.Uri;
import android.os.ParcelFileDescriptor;
import android.provider.OpenableColumns;

import java.io.File;
import java.io.FileNotFoundException;

/**
 * 把「下载/Huawei Share」里的文件用 content:// 暴露给别的应用。
 *
 * <p>Android 7.0 起 {@code file://} 会直接抛 {@code FileUriExposedException}，
 * 安装 APK 必须走 content://。这里不引 androidx，自己写一个最小的
 * ContentProvider 就够用。
 *
 * <p>authority 固定为「包名 + .files」，由 {@link #uriFor(Context, File)} 拼出来。
 */
public final class SharedFileProvider extends ContentProvider {
    public static String authority(Context context) {
        return context.getPackageName() + ".files";
    }

    public static Uri uriFor(Context context, File file) {
        return new Uri.Builder()
                .scheme("content")
                .authority(authority(context))
                .appendPath(file.getName())
                .build();
    }

    @Override
    public boolean onCreate() {
        return true;
    }

    /**
     * 对外暴露两个目录：
     * <ul>
     *   <li>应用专属收件目录（{@link ReceiveStore#pick}）——真正能按路径读的地方；
     *   <li>公共「下载/Huawei Share」——分区存储下只有 MediaStore 能写，读倒是可以。
     * </ul>
     * 先找前者，找不到再找后者。
     */
    private File resolve(Uri uri) throws FileNotFoundException {
        java.util.List<String> segments = uri.getPathSegments();
        if (segments.size() != 1) {
            throw new FileNotFoundException("只支持直接文件: " + uri);
        }
        String name = segments.get(0);
        if (name.contains("/") || name.contains("\\") || name.equals("..") || name.isEmpty()) {
            throw new FileNotFoundException("非法文件名: " + name);
        }
        Context context = getContext();
        if (context == null) {
            throw new FileNotFoundException("provider 未附加到 Context");
        }
        File[] roots = new File[]{
                ReceiveStore.pick(context),
                ReceiveStore.publicDir(),
        };
        for (File root : roots) {
            File target = new File(root, name);
            if (target.isFile()) {
                return target;
            }
        }
        throw new FileNotFoundException("文件不存在: " + name);
    }

    @Override
    public ParcelFileDescriptor openFile(Uri uri, String mode) throws FileNotFoundException {
        File file = resolve(uri);
        int flags = "r".equals(mode)
                ? ParcelFileDescriptor.MODE_READ_ONLY
                : ParcelFileDescriptor.MODE_READ_ONLY;
        return ParcelFileDescriptor.open(file, flags);
    }

    @Override
    public Cursor query(Uri uri, String[] projection, String selection,
                        String[] selectionArgs, String sortOrder) {
        File file;
        try {
            file = resolve(uri);
        } catch (FileNotFoundException e) {
            return null;
        }
        String[] cols = projection != null
                ? projection
                : new String[]{OpenableColumns.DISPLAY_NAME, OpenableColumns.SIZE};
        MatrixCursor cursor = new MatrixCursor(cols, 1);
        Object[] row = new Object[cols.length];
        for (int i = 0; i < cols.length; i++) {
            switch (cols[i]) {
                case OpenableColumns.DISPLAY_NAME:
                    row[i] = file.getName();
                    break;
                case OpenableColumns.SIZE:
                    row[i] = file.length();
                    break;
                default:
                    row[i] = null;
                    break;
            }
        }
        cursor.addRow(row);
        return cursor;
    }

    @Override
    public String getType(Uri uri) {
        try {
            return ReceiveStore.mimeOf(resolve(uri).getName());
        } catch (FileNotFoundException e) {
            return null;
        }
    }

    @Override
    public Uri insert(Uri uri, ContentValues values) {
        throw new UnsupportedOperationException("只读");
    }

    @Override
    public int delete(Uri uri, String selection, String[] selectionArgs) {
        throw new UnsupportedOperationException("只读");
    }

    @Override
    public int update(Uri uri, ContentValues values, String selection, String[] selectionArgs) {
        throw new UnsupportedOperationException("只读");
    }
}
