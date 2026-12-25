// Ảnh trên iPhone / iPad (gọi từ ScreenshotSignal.cs và PhotoGallery.cs).
//  - Chụp màn hình: iOS chỉ báo "vừa chụp xong" (UIApplicationUserDidTakeScreenshotNotification), không đưa ảnh. Không cần quyền.
//  - Lưu vào Ảnh: chỉ xin quyền THÊM ảnh (add-only, iOS 14 trở lên), không đọc được thư viện. Lời giải thích ở Info.plist do Editor/GalleryPlist.cs thêm.
#import <Foundation/Foundation.h>
#import <Photos/Photos.h>
#import <UIKit/UIKit.h>

static int pawShots = 0;
static id pawObserver = nil;

extern "C" {

void PawPhotos_Watch(void)
{
    if (pawObserver != nil) return;
    pawObserver = [[NSNotificationCenter defaultCenter] addObserverForName:UIApplicationUserDidTakeScreenshotNotification
                                                                    object:nil
                                                                     queue:[NSOperationQueue mainQueue]
                                                                usingBlock:^(NSNotification *note) { pawShots++; }];
}

/// Số lần chụp màn hình từ lần hỏi trước.
int PawPhotos_Shots(void)
{
    int n = pawShots;
    pawShots = 0;
    return n;
}

/// done: 0 = đã lưu, 1 = người dùng không cho, 2 = lỗi. Luôn gọi lại ở luồng chính.
void PawPhotos_Save(const void *bytes, int length, void (*done)(int))
{
    NSData *jpg = [NSData dataWithBytes:bytes length:(NSUInteger)length];
    void (^finish)(int) = ^(int result) { dispatch_async(dispatch_get_main_queue(), ^{ done(result); }); };
    if (@available(iOS 14, *)) {
        [PHPhotoLibrary requestAuthorizationForAccessLevel:PHAccessLevelAddOnly handler:^(PHAuthorizationStatus status) {
            if (status != PHAuthorizationStatusAuthorized && status != PHAuthorizationStatusLimited) {
                finish(1);
                return;
            }
            [[PHPhotoLibrary sharedPhotoLibrary] performChanges:^{
                PHAssetCreationRequest *request = [PHAssetCreationRequest creationRequestForAsset];
                [request addResourceWithType:PHAssetResourceTypePhoto data:jpg options:nil];
            } completionHandler:^(BOOL ok, NSError *error) { finish(ok ? 0 : 2); }];
        }];
    } else {
        finish(2);
    }
}

}
