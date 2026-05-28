//
//  TrackSDKWrapper.m
//  HWUnityModule
//
//  Created by neilhe on 2021/3/15.
//

#import "UnityAppController.h"

/*
 虽然没看到调用的地方，但是其实unity里面会写完全相同的方法名data_report_track 和 data_report_profile_set
 具体见文档https://wepie.feishu.cn/wiki/EPIrw5NaeicGVLkN3f8cec8dn0w
 */
static void s_convertToDictionary(const char *json, NSDictionary **properties_dict) {
    NSString *json_string = json != NULL ? [NSString stringWithUTF8String:json] : nil;
    if (json_string) {
        *properties_dict = [NSJSONSerialization JSONObjectWithData:[json_string dataUsingEncoding:NSUTF8StringEncoding] options:kNilOptions error:nil];
    }
}

extern "C" void data_report_track(const char *eventName, const char *properties) {
    NSString *event = [NSString stringWithCString:eventName encoding:NSUTF8StringEncoding];
    NSDictionary *eventProps = nil;
    s_convertToDictionary(properties, &eventProps);
    
    id<UnityAppControllerDelegate> de = GetAppController().registerDelegate;
    if ([de respondsToSelector:@selector(hw_track:properties:)]) {
        [de hw_track:event properties:eventProps];
    }
}

extern "C" void data_report_profile_set(const char *properties) {
    NSDictionary *profileProps = nil;
    s_convertToDictionary(properties, &profileProps);
    id<UnityAppControllerDelegate> de = GetAppController().registerDelegate;
    if ([de respondsToSelector:@selector(hw_trackSetProfiles:)]) {
        [de hw_trackSetProfiles:profileProps];
    }
}

extern "C" void technical_data_report_track(const char *eventName, const char *properties) {
    NSString *event = [NSString stringWithCString:eventName encoding:NSUTF8StringEncoding];
    NSDictionary *eventProps = nil;
    s_convertToDictionary(properties, &eventProps);
    
    id<UnityAppControllerDelegate> de = GetAppController().registerDelegate;
    if ([de respondsToSelector:@selector(hw_technicalTrack:properties:)]) {
        [de hw_technicalTrack:event properties:eventProps];
    }
}

extern "C" void technical_data_report_profile_set(const char *properties) {
    NSDictionary *profileProps = nil;
    s_convertToDictionary(properties, &profileProps);
    id<UnityAppControllerDelegate> de = GetAppController().registerDelegate;
    if ([de respondsToSelector:@selector(hw_technicalTrackSetProfiles:)]) {
        [de hw_technicalTrackSetProfiles:profileProps];
    }
}
