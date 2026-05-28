//  Copyright © 2021 Tencent. All rights reserved.

#ifndef __TX_VOD_SDK_EVENT_DEF_H__
#define __TX_VOD_SDK_EVENT_DEF_H__

#import "TXLiveSDKEventDef.h"

/**
 *  事件码和错误码定义
 *  以下为点播播放器的事件码和错误码
 */

enum TXVODEventID
{
    /////////////////////////////////////////////////////////////////////////////////
    //       播放相关错误码、事件码和警告码
    /////////////////////////////////////////////////////////////////////////////////
    VOD_PLAY_EVT_RCV_FIRST_I_FRAME                  =  2003,     ///< 播放事件: 成功接受到第一个视频帧
    VOD_PLAY_EVT_RCV_FIRST_AUDIO_FRAME              =  2026,     ///< 播放事件: 成功接受到第一个音频帧
    VOD_PLAY_EVT_PLAY_BEGIN                         =  2004,     ///< 播放事件: 播放已经开始
    VOD_PLAY_EVT_PLAY_PROGRESS                      =  2005,     ///< 播放事件: 播放进度更新，点播播放器（VodPlayer）专用
    VOD_PLAY_EVT_PLAY_END                           =  2006,     ///< 播放事件: 播放已经结束
    VOD_PLAY_EVT_PLAY_LOADING                       =  2007,     ///< 播放事件: 数据缓冲中
    VOD_PLAY_EVT_START_VIDEO_DECODER                =  2008,     ///< 播放事件: 视频解码器已经启动
    VOD_PLAY_EVT_CHANGE_RESOLUTION                  =  2009,     ///< 播放事件: 视频分辨率发生变化
    VOD_PLAY_EVT_GET_PLAYINFO_SUCC                  =  2010,     ///< 播放事件: 成功获取到点播文件的信息，点播播放器（VodPlayer）专用
    VOD_PLAY_EVT_CHANGE_ROTATION                    =  2011,     ///< 播放事件: MP4 视频的旋转角度发生变化，点播播放器（VodPlayer）专用
    VOD_PLAY_EVT_GET_MESSAGE                        =  2012,     ///< 播放事件: 接收到视频流中的 SEI 消息（https://cloud.tencent.com/document/product/454/7880#Message）
    VOD_PLAY_EVT_VOD_PLAY_PREPARED                  =  2013,     ///< 播放事件: 视频加载完毕，点播播放器（VodPlayer）专用
    VOD_PLAY_EVT_VOD_LOADING_END                    =  2014,     ///< 播放事件: 视频缓冲结束，点播播放器（VodPlayer）专用
    VOD_PLAY_EVT_STREAM_SWITCH_SUCC                 =  2015,     ///< 播放事件: 已经成功完成切流（在不同清晰度的视频流之间进行切换）
    VOD_PLAY_EVT_VOD_PLAY_TCP_CONNECT_SUCC          =  2016,     ///<   TCP 连接成功
    VOD_PLAY_EVT_VOD_PLAY_FIRST_VIDEO_PACKET        =  2017,     ///<   收到首帧数据
    VOD_PLAY_EVT_VOD_PLAY_DNS_RESOLVED              =  2018,     ///<   DNS 解析完成
    VOD_PLAY_EVT_VOD_PLAY_SEEK_COMPLETE             =  2019,     ///<   视频播放 Seek 完成
    VOD_PLAY_EVT_AUDIO_SESSION_INTERRUPT            =  2032,     ///< 播放事件: Audio Session 被其他 App 中断（仅适用于 iOS 平台）
    VOD_PLAY_ERR_NET_DISCONNECT                     = -2301,     ///< 直播错误: 网络连接断开（已经经过三次重试并且未能重连成功）。
    VOD_PLAY_ERR_FILE_NOT_FOUND                     = -2303,     ///< 点播错误: 播放文件不存在
    VOD_PLAY_ERR_HLS_KEY                            = -2305,     ///< 点播错误: HLS 解码 KEY 获取失败
    VOD_PLAY_ERR_GET_PLAYINFO_FAIL                  = -2306,     ///< 点播错误: 获取点播文件的文件信息失败
};

/**
*  兼容定义
*  用于兼容老版本的错误码定义，请在代码中尽量使用右侧的新定义
*/

#define EVT_VOD_PLAY_TCP_CONNECT_SUCC          VOD_PLAY_EVT_VOD_PLAY_TCP_CONNECT_SUCC
#define EVT_VOD_PLAY_FIRST_VIDEO_PACKET        VOD_PLAY_EVT_VOD_PLAY_FIRST_VIDEO_PACKET
#define EVT_VOD_PLAY_DNS_RESOLVED              VOD_PLAY_EVT_VOD_PLAY_DNS_RESOLVED
#define EVT_VOD_PLAY_SEEK_COMPLETE             VOD_PLAY_EVT_VOD_PLAY_SEEK_COMPLETE

/**
 *  画中画控制器状态
 */
typedef NS_ENUM(NSInteger,  TX_VOD_PLAYER_PIP_STATE) {
    TX_VOD_PLAYER_PIP_STATE_UNDEFINED      = 0,  ///<  未设置状态
    TX_VOD_PLAYER_PIP_STATE_WILL_START     = 1,  ///<  画中画即将开始
    TX_VOD_PLAYER_PIP_STATE_DID_START      = 2,  ///<  画中画已经开始
    TX_VOD_PLAYER_PIP_STATE_WILL_STOP      = 3,  ///<  画中画即将结束
    TX_VOD_PLAYER_PIP_STATE_DID_STOP       = 4,  ///<  画中画已经结束
    TX_VOD_PLAYER_PIP_STATE_RESTORE_UI     = 5,  ///<  重置UI
};

/**
 *  画中画错误类型
 */
typedef NS_ENUM(NSInteger,  TX_VOD_PLAYER_PIP_ERROR_TYPE) {
    TX_VOD_PLAYER_PIP_ERROR_TYPE_NONE                  = 0,  ///<   无错误
    TX_VOD_PLAYER_PIP_ERROR_TYPE_DEVICE_NOT_SUPPORT    = 1,  ///<   设备或系统版本不支持（iPad iOS9+ 才支持PIP）
    TX_VOD_PLAYER_PIP_ERROR_TYPE_PLAYER_NOT_SUPPORT    = 2,  ///<   播放器不支持
    TX_VOD_PLAYER_PIP_ERROR_TYPE_VIDEO_NOT_SUPPORT     = 3,  ///<   视频不支持
    TX_VOD_PLAYER_PIP_ERROR_TYPE_PIP_IS_NOT_POSSIBLE   = 4,  ///<   PIP控制器不可用
    TX_VOD_PLAYER_PIP_ERROR_TYPE_ERROR_FROM_SYSTEM     = 5,  ///<   PIP控制器报错
     
    TX_VOD_PLAYER_PIP_ERROR_TYPE_PLAYER_NOT_EXIST      = 10, ///<   播放器对象不存在
    TX_VOD_PLAYER_PIP_ERROR_TYPE_PIP_IS_RUNNING        = 11, ///<   PIP功能已经运行
    TX_VOD_PLAYER_PIP_ERROR_TYPE_PIP_NOT_RUNNING       = 12, ///<   PIP功能没有启动
};

#endif  // __TX_VOD_SDK_EVENT_DEF_H__
