// FrogsPhotos (Dec 2026): the share sheet on iPhone and iPad, for photo mode (PhotoAlbum.cs).
// Save Image, Messages, AirDrop and so on. "Save Image" asks the first time; the words it uses are
// put in Info.plist by Editor/PhotoPermission.cs.
#import <TargetConditionals.h>
#if TARGET_OS_IOS && !TARGET_OS_TV
#import <Foundation/Foundation.h>
#import <UIKit/UIKit.h>

extern "C" UIViewController *UnityGetGLViewController(void);

extern "C" void FrogsPhotoShare(const char *path)
{
    NSString *file = path ? [NSString stringWithUTF8String:path] : nil;
    if (file == nil) return;
    NSURL *url = [NSURL fileURLWithPath:file];
    dispatch_async(dispatch_get_main_queue(), ^{
        UIViewController *top = UnityGetGLViewController();
        while (top.presentedViewController != nil) top = top.presentedViewController;
        if (top == nil) return;
        UIActivityViewController *sheet = [[UIActivityViewController alloc] initWithActivityItems:@[ url ] applicationActivities:nil];
        // On an iPad it's a bubble, and a bubble needs something to point at.
        UIPopoverPresentationController *bubble = sheet.popoverPresentationController;
        if (bubble != nil) {
            bubble.sourceView = top.view;
            bubble.sourceRect = CGRectMake(CGRectGetMidX(top.view.bounds), CGRectGetMaxY(top.view.bounds) - 40.0, 1.0, 1.0);
            bubble.permittedArrowDirections = UIPopoverArrowDirectionDown;
        }
        [top presentViewController:sheet animated:YES completion:nil];
    });
}
#endif
