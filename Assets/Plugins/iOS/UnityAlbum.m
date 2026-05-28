//
//  UnityAlbum.m
//  Unity-iPhone
//
//  Created by tu jinqiu on 2020/12/1.
//

#import "UnityAlbum.h"

@interface UnityAlbum () <UIImagePickerControllerDelegate, UINavigationControllerDelegate>

+ (instancetype)sharedAlbum;

@end

@implementation UnityAlbum

+ (instancetype)sharedAlbum
{
    static UnityAlbum *instance = nil;
    static dispatch_once_t onceToken;
    dispatch_once(&onceToken, ^{
        instance = [UnityAlbum new];
    });
    return instance;
}

- (void)showPicker
{
    UIImagePickerController *picker = [[UIImagePickerController alloc] init];
    UIViewController *currentVC = UnityGetGLViewController();
    picker.sourceType = UIImagePickerControllerSourceTypePhotoLibrary;
    picker.mediaTypes = @[@"public.image"];
    picker.delegate = self;
    [currentVC presentViewController:picker animated:YES completion:nil];
}

- (void)imagePickerController:(UIImagePickerController *)picker didFinishPickingMediaWithInfo:(NSDictionary<UIImagePickerControllerInfoKey,id> *)info
{
    UIImage *image = [info objectForKey:UIImagePickerControllerOriginalImage];
    if (image) {
        NSData *data = UIImagePNGRepresentation(image);
        NSString *encodedImageStr = [data base64EncodedStringWithOptions:NSDataBase64Encoding64CharacterLineLength];
        UnitySendMessage("CaptureActions", "PickImageCallBackBase64", encodedImageStr.UTF8String);
    }
    [picker dismissViewControllerAnimated:YES completion:nil];
}

- (void)imagePickerControllerDidCancel:(UIImagePickerController *)picker
{
    [picker dismissViewControllerAnimated:YES completion:nil];
}

@end

#ifdef __cplusplus
extern "C" {
#endif

void OpenAlbum()
{
    [[UnityAlbum sharedAlbum] showPicker];
}

#ifdef __cplusplus
} // extern "C"
#endif

